# Needs checking — Group VY

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group VY - one wall that will not take its new top, a cell joined to its neighbour, a duct with no face, and names that are said, repaired on 2026-12-28 - PARTLY RUN ON REVIT 2024 (2026-12-28)

**Tracked as GitHub issue [#2719](https://github.com/Ajmalpshaik/Heron-AI/issues/2719) since 2026-12-28** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** everyday jobs on Revit 2024 showed eight walls lost to one Revit would not shape ([row 5b-3090](../fragment-issues/row-5b-3090.md)), a curtain wall read with a
panel too many ([row 5b-3091](../fragment-issues/row-5b-3091.md)), a wall just embedded told as cutting none ([row 5b-3092](../fragment-issues/row-5b-3092.md)), a gable refused with no way on
([row 5b-3093](../fragment-issues/row-5b-3093.md)), a copy of no view read as done ([row 5b-3094](../fragment-issues/row-5b-3094.md)), tags told as overlapping that were only near
([row 5b-3095](../fragment-issues/row-5b-3095.md)), ducts and openings with *no flat face* and no reason ([row 5b-3096](../fragment-issues/row-5b-3096.md), [row 5b-3097](../fragment-issues/row-5b-3097.md)) and
crooked joints told as fittings ([row 5b-3098](../fragment-issues/row-5b-3098.md)), and a fitting family
just loaded that no tool could use ([row 5b-3099](../fragment-issues/row-5b-3099.md)). Older rows were taken in with them: 5b-2464, 5b-2632, 5b-2650, 5b-2652, 5b-2654, 5b-2708, 5b-2978 and 5b-2993.
All repaired by a session with no Revit.

**What was checked without Revit:** the C# compiles for Revit 2020 to 2027. `tests/test_one_wall_refused_keeps_the_others.py`,
`tests/test_curtain_walls_say_what_is_there.py`, `tests/test_roof_edges_say_where.py`, `tests/test_tags_and_views_say_which.py`, `tests/test_tees_falls_and_circuits.py`,
`tests/test_offset_is_whole.py`, `tests/test_openings_on_a_slant.py`, `tests/test_line_style_names.py`, `tests/test_side_ports_line_up.py`, `tests/test_region_small_arcs.py`, `tests/test_the_reason_is_told.py` and
`tests/test_levels_and_copied_values_run.py` run the cards' own C#, whole or in part, against a stand-in. The dimension, the four view names and the fittings of
VY40 to VY42 are checked by their text alone. **Nothing here is a proof.**

**Where:** a scratch project, nothing saved. Every change through `revit_change` with one Undo after it. *REFUSED*, *NOTHING CHANGED*, *KEPT*
and *ANSWERED* are the word the answer opens with. Revit 2024 first, then VY35 and VY36.

| ID | Do this | Pass looks like |
|---|---|---|
| | *`SHAPE_WALL_TOPS_TO_ROOF`, version 2* | |
| **VY1** | Eight walls of a house under a main roof and a wing roof, one of them held by its corners | KEPT. That wall in `refused` with Revit's words and no profile left on it, each other one told on its own. No box |
| **VY2** | The same with walls none of which has an edited profile yet: good ones and the one that is held, in one call | KEPT, the good ones shaped, the one named |
| **VY32** | *Must be refused:* the held wall alone; then `DISALLOW_JOIN` as the answer says; then the wall again | Taken back whole, nothing modified: *Not one wall was shaped*, the wall at its start and at its end, `whichEnd=both`. Then shaped, the corner open |
| **VY33** | A gable wall whose ridge stands midway between two 50 mm steps | One point at the ridge, at the roof's own height, not two 14 mm under it |
| | *`REPORT_CURTAIN_ELEMENTS`, version 5* | |
| **VY3** | A curtain wall of 16 cells with two of them joined | 15 panels, `joinedCells` 1, *joined to a neighbour* with its id |
| **VY4** | A curtain wall with every cell whole | The count version 4 gave, no word of a joined cell |
| | *`SET_CURTAIN_WALL_EMBED`, version 2* | |
| **VY5** | `embed=yes`, a curtain wall drawn along a basic wall, the box off | KEPT, *not seen yet* and how to look. The basic wall's area down after it |
| **VY6** | VY5 once more | NOTHING CHANGED, *cuts* and the basic wall's name and id |
| **VY34** | `embed=no` on that wall, twice | KEPT, then NOTHING CHANGED. Both times *still cuts*, the wall stays embedded, and Uncut Geometry named. The area as it was |
| | *`SLOPE_ROOF_EDGES`, version 4* | |
| **VY7** | *Must be refused:* a square roof, `roofShape=gable`; then `roofShape=edges`, `edgeNumbers=1, 3` | REFUSED with both pairs and where each edge is; then a gable |
| | *`DUPLICATE_VIEWS`, version 7, and `ARRANGE_TAGS`, version 6* | |
| **VY8** | *Must be refused:* `DUPLICATE_VIEWS` after a find that found no view, no `templateName` | REFUSED, naming `FIND_VIEWS` and `templateName` |
| **VY9** | Two tags on each other, `minGapMm=3`; then again | Moved, `stillOverlapping` empty; tags nearer than the gap in `nearerThanGap` with a sentence. Then *had to move*: none |
| **VY10** | *Must stay:* two tags on each other, both pinned | Both in `stillOverlapping`, named as still on each other |
| | *`CREATE_LINEAR_DIMENSION`, version 7* | |
| **VY11** | *Must be refused:* a plan at Coarse, `face ID left` and `face ID right` of a duct; then at Medium | REFUSED once, not twice: one line at Coarse, *Medium or Fine*; then drawn |
| **VY12** | *Must be refused:* the same of a pipe at Medium | REFUSED, *Fine* |
| **VY13** | *Must be refused:* `face ID left` of an opening family that is a void alone; then `family ID Left` | REFUSED, *no solid at all*, its own references named; then drawn |
| | *`CHECK_SLEEVE_SIZE`, version 6* | |
| **VY14** | A sleeve with Width 300 on it and a Diameter on its type | *Width = 300 mm* |
| **VY15** | Two sleeves found by a find, a duct selected, `expect_from` that find | The two found are checked. Version 5 was refused before it was sent |
| | *`FIT_MEP_JOINTS`, version 8* | |
| **VY16** | An arm 15 mm to the side of the main's middle line, `toleranceMm=20` | The tee, and *15 mm out of line* with the arm to move |
| **VY17** | *Must be refused:* an arm 15 mm from the end of a 100 mm main, `toleranceMm=5`; then the value it names | Taken back, naming the stub and `toleranceMm=17`; then an elbow |
| | *A fitting family loaded and never placed: load it, place none, and set it in the type's rule* | |
| **VY37** | `FIT_MEP_JOINTS` 8, two pipes end to end, the rule set by hand in Revit; first as a dry run, then kept; then two pipes 40 mm apart with another such family | The dry run leaves nothing. Then the union of that family, *Never placed yet in this model* with its name. Then nothing fitted, and the family's type not switched on |
| **VY38** | `SET_ROUTING_PREFERENCE` 6 puts it in the Unions row; first as a dry run, then kept; then a union drawn by hand | The dry run leaves nothing. Then *was switched on*, and Revit makes the union |
| **VY39** | `OFFSET_MEP_SECTION` 5, an elbow family of that kind; first an offset too short for it | REFUSED and nothing changed; then four elbows of it, and it is said |
| **VY40** | `DRAW_MEP_FROM_CAD` 3, one corner on the layer; first `previewOnly=true` | The preview changes nothing; then the elbow of it |
| **VY41** | `CREATE_PARALLEL_RUNS` 2, an L of two pipes, two copies | Two copies with elbows of it, and it is said. Undo once |
| **VY42** | `CREATE_MEP_RUNS` 11, a round flex onto an open rectangular duct, `joinEnds=true`, a transition of that kind | Joined through it, and it is said |
| **VY43** | `FIT_MEP_JOINTS` on a cable tray branch, the tee of the tray type of that kind | The tee, and it is said |
| | *A line style by the name that is seen* | |
| **VY18** | *Must be refused:* `SET_OBJECT_STYLE` 3, `Thin Lines` | REFUSED, it is a line style, `CREATE_LINE_STYLE` named |
| **VY19** | `SET_GRAPHIC_DISPLAY_OPTIONS` 4, silhouettes `thin lines`; then with a line style *Thin Lines* of the project's own | On; then *Thin Lines* takes the project's own and `thin lines` is refused naming both |
| **VY20** | `TRANSFER_LINE_STYLES_BETWEEN_DOCUMENTS` 4, a source style *Thin Lines* | In `clashed`, no second one made |
| **VY21** | `APPLY_VISUAL_PRESET` 7 with silhouettes, a line style *Wide Lines* of the project's own | Revit's own *&lt;Wide Lines&gt;* |
| | *Four tools that make a view, and say its name* | |
| **VY22** | `CREATE_PLAN_VIEW` 5, no name | The plan's name as in the Project Browser, id, level and scale |
| **VY23** | `CREATE_DRAFTING_VIEW` 3, no name, scale 10 | The view's name, id and 1:10 |
| **VY24** | `CREATE_ROOM_ELEVATIONS` 5, two slots | Both views by name and id |
| **VY25** | *Must be refused:* `CREATE_3D_VIEW` 4, the name another 3D view has; then a new name | REFUSED with that view and its id, no new view; then its name, id and scale |
| | *A shape whose sides cross* | |
| **VY26** | *Must be refused:* `0,0; 1000,1000; 1000,0; 0,1000` in `CREATE_OPENING` 9, `CREATE_FAMILY_FORMS` 9, `DRAW_FAMILY_DETAIL_LINES` 7, `DRAW_FAMILY_FILLED_REGION` 6 and `DRAW_FAMILY_SYMBOLIC_LINES` 5 | REFUSED each time, *its sides cross*, nothing made |
| | *`COPY_PARAMETER_VALUE`, version 5* | |
| **VY27** | *Must be refused:* floors, *Area* into a shared Length parameter | REFUSED, *measured as area* and *as length*. The parameter as it was |
| **VY28** | Ducts, *Width* into a shared Length parameter | KEPT, the same length |
| | *`CHECK_FAMILY_STANDARDS`, version 7* | |
| **VY29** | A valve with two DN100 ends on one line and a DN20 drain port | PASS, the two ends and the side port named |
| **VY30** | VY29 with one end 5 mm to the side | WARN, 5 mm off one line |
| **VY31** | An angle valve with a drain port | *Not checked*, no two ends face opposite ways |
| | *Other releases* | |
| **VY35** | Revit 2020: VY3, VY7, VY11, VY14, VY17, VY19, VY25, VY27 and VY37 | As on Revit 2024 |
| **VY36** | Revit 2027: VY1, VY5, VY11, VY25, VY27 and VY37 | As on Revit 2024 |

### Run on Revit 2024, 2026-12-28

Scratch project, by the parent session, the branch at 4788aed79.

| Check | Result |
|---|---|
| VY1 | **PASS.** Revit's words: *Can't keep elements joined*. The other walls had a profile already and were told so |
| VY2 | NOT RUN with the held wall in the call. Four fresh walls and one more under a gable: all shaped; again: REFUSED |
| VY3, VY6, VY7, VY8 | **PASS** |
| VY9, VY10 | **PASS** |
| VY11, VY12 | **PASS.** The one reason was printed twice; mended since |
| VY14 | **PASS** |
| VY16, VY17 | **PASS** |
| VY18 | **PASS** |
| VY19 | **PASS** for `thin lines`. With a style of the project's own: NOT RUN |
| VY32 | At 4788aed79 it read KEPT with nothing shaped. DISALLOW_JOIN on both ends let the wall be shaped, 3600 to 3831; the join allowed again was rolled back. Mended since: run again |
| VY33 | FAIL at 4788aed79: two points at 5318, the roof is at 5332. Mended since: run again |
| VY34 | FAIL at 4788aed79: the answer said the area goes up, and it stayed 27 square metres. Mended since: run again |
| VY4, VY5, VY13, VY15, VY20 to VY31, VY35 to VY43 | NOT RUN |
