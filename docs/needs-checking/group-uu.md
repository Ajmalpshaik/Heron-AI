# Needs checking — Group UU

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-12-28 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group UU - what was not done is told as not done, with the real reason, repaired on 2026-12-28 - PARTLY RUN ON REVIT 2024 (2026-12-28)

**Tracked as GitHub issue [#2469](https://github.com/Ajmalpshaik/Heron-AI/issues/2469) since 2026-12-28** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** each of these was seen in Revit 2024 on 2026-12-28 and repaired the same day by a session
with no Revit. What ran since is at the end. **Nothing here is a proof.**

**Where:** a copy of one of Revit's own samples, or a new scratch model; **never a real job model.** Revit 2024 first.

**How the calls are written:** each line of `values` is one `name=value`. `[ ]` is what to fill in from the model.

| ID | Do this | Pass looks like |
|---|---|---|
| | *SET_CROP_BOX_SETTINGS version 3 and SET_VIEW_CROP version 5* ([row 5b-2570](../fragment-issues/row-5b-2570.md)) | |
| **UU1** | `revit_change` `SET_CROP_BOX_SETTINGS`, `views=[a drafting view]`, `cropActive=on`; then a legend; then the drafting view, a floor plan, a section and a 3D view together, and Undo | **Must refuse** the first two: REFUSED, the view named with *has no crop of its own*, nothing modified. The last is KEPT with `changed` 3 and the drafting view alone in `refused` |
| **UU2** | A few lines of a drafting view selected: `revit_change` `SET_VIEW_CROP`, `view=[that view]`, `marginMm=100`; then no selection and `corners=0,0,0; 3000,0,0; 3000,2000,0; 0,2000,0`. Then two walls of a plan with `view=[the plan]`, `marginMm=500`, and Undo | **Must refuse** the first two: REFUSED, *has no crop region to set - it is drawn on paper, not cut from the model*. The last crops the plan round the walls, as version 4 did |
| | *A refusal reads REFUSED: CREATE_FLOOR version 7, ADD_DATUM_LEADERS 3, OFFSET_PART_FACES 3, REMOVE_SCHEDULE_FIELDS 3, SET_SCHEDULE_FILTERS 4, CREATE_PIPE_SEGMENT 3, SET_ROUTING_PREFERENCE 5, PLACE_HOSTED_FAMILY 8, DISALLOW_JOIN 5* ([row 5b-2571](../fragment-issues/row-5b-2571.md)) | |
| **UU3** | `revit_change` `CREATE_FLOOR`, `boundary=0,0,0; 4000,0; 4000,3000,0; 0,3000,0`, `level=[a level]`, `floorType=[a floor type]`; then the second point written `4000,0,0`, and Undo | **Must refuse** the first: REFUSED, the point named in `problem`, no floor. The second is KEPT, one floor |
| **UU4** | One grid with a bubble in the plan, selected: `revit_change` `ADD_DATUM_LEADERS`, `view=[the plan]`, `ends=middle`; then `ends=` empty, twice, and Undo | **Must refuse** the first: REFUSED. Then KEPT; then NOTHING CHANGED, because the elbow is there |
| **UU5** | One wall that is not a part, selected: `revit_change` `OFFSET_PART_FACES`, `faces=top`, `offsetMm=20` | **Must refuse:** REFUSED, the wall named as not a part |
| **UU6** | One schedule: `revit_change` `REMOVE_SCHEDULE_FIELDS`, `fieldNames=[a name it has not got]`, `hideOnly=false`, `removeDependentRules=false`; then that name and a real column together, and Undo | **Must refuse** the first: REFUSED, the name in `refused`. The second is KEPT, the column gone |
| **UU7** | One schedule: `revit_change` `SET_SCHEDULE_FILTERS`, `filterFieldName=[a column it has not got]`, `filterValue=X`, `matchType=equals` | **Must refuse:** REFUSED, and every filter it had still there |
| **UU8** | `revit_change` `CREATE_PIPE_SEGMENT`, `segmentName=[a segment the project has]`, `materialName=[its material]`, `copyFrom=[the same segment]`, `nominalEqualsOd=false`, `replaceSizes=false` | **Must refuse:** REFUSED, *already* in `problem`, and no second segment |
| **UU9** | One pipe type selected: `revit_change` `SET_ROUTING_PREFERENCE`, `group=Elbows`, `partName=[an elbow the project has]`, with no `ruleIndex`; then with the index and the part the rule already has | **Must refuse** the first: REFUSED, asking for the `ruleIndex`. The second is NOTHING CHANGED |
| **UU10** | `revit_change` `PLACE_HOSTED_FAMILY`, `symbol=[a door type]`, `level=[a level]`, `points=[a point far from any wall]`, `toRoomAt=[a point beside it]`, `hingeAt=[another point beside it]`, `sillHeight=` and `rotation=` empty; the add-in refuses an EMPTY list of points, so both have to be given. Then a point on a wall with `rotation=abc`; then with it empty, and Undo | **Must refuse** the first two: REFUSED, each with its own reason. The last is KEPT, one door |
| **UU11** | One floor selected: `revit_change` `DISALLOW_JOIN`, `whichEnd=both`, `allowJoin=false`; then the floor and one wall, and Undo | **Must refuse** the first: REFUSED, *neither a wall nor structural framing*. The second is KEPT with `changed` 1 and the floor in `unsupported` |
| | *SET_ELEMENT_PHASE version 3* ([row 5b-2572](../fragment-issues/row-5b-2572.md)) | |
| **UU12** | One wall tag selected: `revit_change` `SET_ELEMENT_PHASE`, `phaseId=[a phase]`, `whichPhase=created`; then the tag and its wall, the wall on another phase, and Undo | **Must refuse** the first: REFUSED, *this kind has no phase of its own*, by category. The second is KEPT with the wall alone in `changed` |
| | *REPORT_SPRINKLER_LAYOUT_SPACES version 3* ([row 5b-2573](../fragment-issues/row-5b-2573.md)) | |
| ~~**UU13**~~ | `revit_read` `REPORT_SPRINKLER_LAYOUT_SPACES`, `spaces=[a Space's element id]`; then its UniqueId, taken from the first answer; then a wall's element id | The first two give the same Space, `spaceCount` 1. The third gives `spaceCount` 0 and says the id is in Walls |
| | *What the view does not show takes no mark: TAG_MATERIAL_OR_MULTI_CATEGORY version 2, ADD_SPOT_ELEVATIONS 2, ADD_SPOT_COORDINATES 2, PLACE_STAIR_TREAD_NUMBERS 2, TAG_AREAS 2, PLACE_SPAN_DIRECTION_SYMBOLS 3* ([row 5b-2544](../fragment-issues/row-5b-2544.md)) | |
| **UU14** | A wall of Level 1 and a wall of Level 2 only, by `FILTER_ELEMENTS_BY_ID`: `revit_change` `TAG_MATERIAL_OR_MULTI_CATEGORY`, `view=[the plan of Level 1]`, `tagType=[a material tag type]`; Undo; then the Level 2 wall alone | KEPT, `tagged` 1, the Level 2 wall in `notShown`. **Must refuse** the second: REFUSED, *None of the 1 element(s) given is shown*, 0 added and 0 modified |
| **UU15** | A floor of Level 1 and one of Level 2, the same way: `ADD_SPOT_ELEVATIONS`, `view=[the plan of Level 1]`, `preferTopFace=true`, `leaderOffsetMm=300`; Undo; then the Level 2 floor alone | KEPT, `placed` 1, the other in `notShown`. **Must refuse** the second |
| ~~**UU16**~~ | The same two floors: `ADD_SPOT_COORDINATES`, `view=[the plan of Level 1]`, `spotType=[a spot coordinate type]`; Undo; the Level 2 floor alone; then that floor with two crossing grids | KEPT, `placed` 1, the other in `notShown`. **Must refuse** the second and the third |
| **UU17** | A stair from Level 1 to Level 2 and one from Level 3 to Level 4: `PLACE_STAIR_TREAD_NUMBERS`, `view=[the plan of Level 1]`; Undo; then the upper stair alone. Then a multistorey stair in the plan of a level it is placed on | KEPT, `placed` 1, the upper run in `notShown`. **Must refuse** the second. The multistorey stair is numbered as version 1 did |
| **UU18** | Two areas of one area plan, one hidden there with Hide in View > Elements: `TAG_AREAS`, `view=[the area plan]`, `tagType=[an area tag type]`; Undo; then the hidden one alone; then, nothing hidden, both, and Undo | KEPT, `tagged` 1, the hidden one in `notShown`. **Must refuse** the second. The last is KEPT, `tagged` 2 |
| **UU19** | Revit 2025 or later. Two structural floors of Level 1, one hidden in the plan the same way: `PLACE_SPAN_DIRECTION_SYMBOLS`, `view=[the plan]`, `symbolType=[a span direction type]`; Undo; then the hidden one alone | KEPT, `placed` 1, the hidden one in `notShown`. **Must refuse** the second |
| | *COPE_FRAMING version 3* ([row 5b-2574](../fragment-issues/row-5b-2574.md)) | |
| **UU20** | Steel, a main beam between two columns and three secondaries that end on it, none coped. All four selected: `revit_change` `COPE_FRAMING`; look at the main in 3D; Undo. Then the main alone; Undo | `coped` 5: each secondary by the main, the main by its two columns. `runsThrough` holds the main, `report` names the three, and the main has no notch at them. The main alone: `coped` 2. **Write down** if a secondary that stops at the main's face is still told apart |
| **UU21** | A main beam with no column and two secondaries ending on it, the main alone selected; then two beams that meet at a corner; then one beam that touches nothing; Undo between | **Must refuse** the first: REFUSED, *runs through where 2 beam(s) end on it*. The corner is cut both ways, as version 2 did. **Must refuse** the last: *meets no structural column and no other beam* |
| | *SET_FAMILY_FORMULA version 8* ([row 5b-2575](../fragment-issues/row-5b-2575.md)); the open half of UH18 in Group UH | |
| **UU22** | A scratch family, types A and B, B current. Lengths LA 100 in A and 200 in B, LD 10, LE holding `LD + 1 mm`: `revit_change` `SET_FAMILY_FORMULA`, `parameterName=LD`, `formula=LA / 4`; `REPORT_FAMILY_PARAMETERS` straight after, in both types; Undo. Then the same formula on a parameter that no formula uses; then `LE + 1 mm` on LD | LD 25 and 50, LE 26 and 51, and the reply names LE as *worked out again* with 51. One Undo takes all of it back. The second says nothing of that. **Must refuse** the last, with Revit's words, and nothing moved |
| | *EDIT_FLOOR_BOUNDARY version 3* ([row 5b-2576](../fragment-issues/row-5b-2576.md)) | |
| **UU23** | Revit 2022 or later. A floor drawn as a circle, selected: `revit_change` `EDIT_FLOOR_BOUNDARY`, `outline=[a square about as large]`, `holes=` empty; Undo | KEPT, `changed` 1, and **no line about dimensions or tags** |
| **UU24** | The same floor with one dimension drawn by hand to its edge, or a square one with a dimension to a side, and an outline that moves that side; Undo | KEPT, and one line: *1 dimension(s) or tag(s)*, with the id of that dimension alone |
| | *REMOVE_SCHEDULE_FIELDS version 4* ([row 5b-2577](../fragment-issues/row-5b-2577.md)) | |
| ~~**UU26**~~ | A schedule with one column hidden already and one shown: `revit_change` `REMOVE_SCHEDULE_FIELDS`, `fieldNames=[the hidden one]`, `hideOnly=true`, `removeDependentRules=false`; then both columns in one call, and Undo | The first: NOTHING CHANGED, `hidden` 0, the column in `alreadyHidden`. Then KEPT, `hidden` 1, the first column alone in `alreadyHidden` |
| | *Recorded, not changed* ([row 5b-2578](../fragment-issues/row-5b-2578.md), [row 5b-2579](../fragment-issues/row-5b-2579.md)) | |
| **UU25** | A scratch family with two size tables, a Text parameter `Table` that names the first, and a length with a `size_lookup` through `Table`; two types: `revit_change` `SET_FAMILY_TYPE_VALUES`, `typeName=all`, `values=Table=[the second table]`; read the length; Undo | **Write down** what the length reads. The second table's value, and the row is closed; the first one's, and the tool has to be repaired |
| **UU27** | A plan with two rooms, one hidden there with Hide in View > Elements: `TAG_ELEMENTS_IN_VIEW` with both, the view and a room tag type; Undo. Then the *Rooms* fill switched off in the view and nothing hidden; Undo. The same with two spaces, and with two zones | **Write down** which get a tag. A tag for the hidden one is the fault recorded. With the fill off, both must be tagged, as today |

### Run on Revit 2024, 2026-12-28

By the parent session through Heron, on scratch models, at 9727c81cc.

| ID | Result |
|---|---|
| UU1 | **PASS, but for the legend and the section.** The drafting view alone: REFUSED. With a plan and a 3D view: KEPT, `changed` 2, the drafting view alone in `refused`. A legend and a section: NOT RUN |
| UU2 | **PASS.** The drafting view by corners: REFUSED. The plan: cropped. The drafting view by its lines: not reported |
| UU3 | **PASS** |
| UU4 | **PASS for the refusal.** The elbow, and the second time: NOT RUN |
| UU5 | **PASS** |
| UU6 | **PASS,** both, at version 3 |
| UU7 | **PASS** |
| UU8 | **PASS** |
| UU9 | **PASS,** both |
| UU10 | **PASS for both refusals,** far from a wall and `rotation=abc`. The door that is placed: not reported. The call as first written could not be sent: the add-in refuses an empty list of points. It is put right above |
| UU11 | **PASS,** both |
| UU12 | **PASS,** both |
| UU13 | **PASS for a wall's id:** *not a Space or a Room - it is in Walls*. A real Space's element id and UniqueId: NOT RUN |
| UU14 | **PASS,** both |
| UU15 | **PASS,** both |
| UU16 | **PASS for the refusal,** the upper floor alone. Both floors, and the crossing grids: NOT RUN |
| UU17 | **PASS for one stair,** numbered. The upper stair, and a multistorey one: NOT RUN |
| UU18 | **PASS,** all three. One of two hidden: `tagged` 1, the other in `notShown`; the hidden one alone: REFUSED; both shown: `tagged` 2 |
| UU19 | NOT RUN, it needs Revit 2025 |
| UU20 | **PASS.** `coped` 5: the main by its 2 columns, and it runs through at 3; each secondary by 1. The main alone: not reported |
| UU21 | **PASS,** all three. REFUSED with the two secondaries named; the corner cut both ways; REFUSED, it meets nothing |
| UU22 | **PASS.** LD 25 and 50, LE 26 and 51 in types A and B, *Also worked out again* with LE at 51.0. One Undo brought back both. A formula nobody uses says nothing of it. The circle was refused and nothing moved. **This is the open half of UH18 in Group UH, and of #2157** |
| UU23 | **PASS.** A round floor to a square of 4000: no line about dimensions |
| UU24 | NOT RUN |
| UU25 | NOT RUN |
| UU26 | **THE FAULT WAS THERE** at version 3: the second hiding was KEPT, and Revit counted no change. **PASS at version 4,** at 7929e392d, on a schedule's *Length* column. First call: KEPT, `hidden` 1, one schedule modified. Second: NOTHING CHANGED, the column in `alreadyHidden`. *Length* with a column that is not there: REFUSED, naming the one not there and the one hidden already. A shown and a hidden one together: NOT RUN |
| UU27 | NOT RUN |

### Run on Revit 2024, 2026-12-28, fourteenth batch

Scratch models and copies of Revit's own samples. Each row names its commit. Nothing is signed
or promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UU1 | **Part, PASS** (main `48cc636e0`): a drafting view REFUSED; the four together KEPT, `changed` 3, the drafting view alone refused | the legend: the model has none |
| UU4 | **Part, FAIL** on the outcome (main `48cc636e0`): *middle* REFUSED; empty KEPT, 1 elbow; again `alreadyHad` 1, but the outcome reads ROLLED BACK and not NOTHING CHANGED. Also seen: an elbow refused as *the bubble is not visible* for an end whose bubble is on. Repaired since: the word stays ROLLED BACK, as the owner decided, and now says Revit counted no change ([row 5b-2833](../fragment-issues/row-5b-2833.md)); the bubble in `ADD_DATUM_LEADERS` version 4 ([row 5b-2832](../fragment-issues/row-5b-2832.md)) | - |
| UU13 | **PASS**, complete (main `48cc636e0`): a real Space by its id and by its UniqueId, `spaceCount` 1 | - |
| UU16 | **PASS**, complete (main `48cc636e0`): both floors, 1 placed and 1 in `notShown`; the upper alone REFUSED; the upper with two crossing grids REFUSED; the lower with grids, 1 placed; again NOTHING CHANGED | - |
| UU17 | **Part, PASS** (main `48cc636e0`): 1 placed, the upper run in `notShown`; the upper alone REFUSED | a multistorey stair |
| UU24 | **FAIL** (main `48cc636e0`, version 3): a square floor with one dimension across two of its edges: an outline that moves a side is ROLLED BACK after Revit's warning box, the model as it was ([row 5b-2576](../fragment-issues/row-5b-2576.md)). Repaired since: version 4, seen right on Revit 2024, Group VK | - |
| UU25 | **FAIL** (main `48cc636e0`): a length with `size_lookup` through a Text parameter stays at the first table's value after `SET_FAMILY_TYPE_VALUES` on all types. Repaired since: version 10, which passed on Revit 2024 ([row 5b-2578](../fragment-issues/row-5b-2578.md)) | - |
| UU26 | **PASS**, complete (main `48cc636e0`): the hidden column alone, `alreadyHidden` and `hidden` 0; then both, `hidden` 1 | - |
| UU27 | **Part, the fault confirmed** (commit `48cc636e0`): a room hidden in the view by element is tagged, *2 placed*, and its tag is not drawn; with the *Rooms* category off and nothing hidden both are tagged, as today | two spaces; two zones |
