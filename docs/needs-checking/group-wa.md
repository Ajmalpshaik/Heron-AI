# Needs checking — Group WA

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group WA - bars in the slab, arms that fall to the drain, dimensions on the side asked, and answers that name what they found, repaired on 2026-12-28 - PARTLY RUN ON REVIT 2024 (2026-12-28)

**Tracked as GitHub issue [#2740](https://github.com/Ajmalpshaik/Heron-AI/issues/2740) since 2026-12-28** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** everyday jobs on Revit 2024 showed bars laid outside their slab ([row 5b-3131](../fragment-issues/row-5b-3131.md)), an arm falling away from its drain
([rows 5b-3132](../fragment-issues/row-5b-3132.md) and [5b-3133](../fragment-issues/row-5b-3133.md)), a mass type glazed ([row 5b-3134](../fragment-issues/row-5b-3134.md)), dimensions on the wrong side
([rows 5b-3135](../fragment-issues/row-5b-3135.md) and [5b-3136](../fragment-issues/row-5b-3136.md)), a filter refused for a blank value ([row 5b-3137](../fragment-issues/row-5b-3137.md)), *Category*
refused as a name two parameters share ([row 5b-3130](../fragment-issues/row-5b-3130.md)), and answers that gave a number, or nothing, where a name was wanted (rows 5b-3139 to 5b-3148). Repaired by a session with no Revit.

**What was checked without Revit:** the C# compiles for Revit 2020, 2024 and 2027. `tests/test_one_name_one_parameter.py`, `tests/test_bars_stand_in_the_slab_run.py`,
`tests/test_arms_fall_to_the_drain_run.py`, `tests/test_a_type_is_no_host_run.py`, `tests/test_dimensions_stand_where_asked_run.py`, `tests/test_answers_name_what_they_found_run.py` and
`tests/test_sections_types_and_dwg_names_run.py` run the cards' own C# against a stand-in, and fail on the cards before. **Nothing here is a proof.**

**Where:** a scratch project, nothing saved. Every change through `revit_change` with one Undo after it. *REFUSED*, *NOTHING CHANGED*, *KEPT*
and *ANSWERED* are the word the answer opens with.

| ID | Do this | Pass looks like |
|---|---|---|
| | *Category, a name two of Revit's own parameters share* | |
| **WA1** | `READ_ELEMENT_PARAMETERS` 11 on three pipes, `parameterName=Category` | *Pipes*, three times |
| **WA2** | `GROUP_AND_COUNT` on what it read; then `SELECT_BY_PARAMETER_VALUE`, Category *Pipes* | One group of three; the same three selected |
| **WA3** | *Must be refused:* a project parameter bound to Pipes under the name of one Revit has already, other values, then WA1 for that name | REFUSED, both parameters named |
| **WA4** | *Must be refused:* `WRITE_ELEMENT_PARAMETERS`, Category | REFUSED, nothing written |
| | *`PLACE_PATH_REINFORCEMENT`, version 3, on one structural slab* | |
| **WA5** | A line along the slab's lower edge drawn left to right, `flip` left out | KEPT, the bars inside the slab, *laid to its other side* |
| **WA6** | *Must be refused:* WA5 again; WA5 drawn right to left | REFUSED with the id that is there. **No `changed:` line, the slab included** |
| **WA7** | *Must be refused:* a line 5 m clear of the slab | REFUSED, *does not lie on*. No `changed:` line |
| **WA8** | *Must be refused:* the edge line of WA5 drawn right to left, `flip=true` | REFUSED, *leave flip out*. No `changed:` line |
| **WA9** | A line 200 mm inside the edge, bars 1200 long, toward the edge | KEPT, *Only 17 %* or near it |
| **WA10** | An edge of a sloped slab, and an edge beside an opening | Bars in the slab. **Write down** the share it says |
| **WA11** | A wall: a level line on its exterior face, then the same again; then a line above the wall drawn both ways | KEPT; REFUSED, naming the id. **Write down** which side Revit's own bars took, and if a `changed:` line came with the refusal |
| | *`SET_MEP_SLOPE`, version 4* | |
| **WA12** | *Must be refused:* a level pipe alone, `anchorEnd=low`; then `anchorEnd=start` | REFUSED with both points; then the start held |
| **WA13** | An arm drawn level that stands on its drain, joined to nothing, *low* | The drain's end held and named, the arm falls to it |
| **WA14** | A pipe that falls already, *low* | Its lower end held, as before |
| **WA15** | An arm joined by an elbow to its riser and only standing on its drain, *low* | The drain's end held, *the end that is joined is the one that moved*. The riser and the elbow still joined |
| **WA16** | *Must be refused:* WA15 with `fallAwayFromAnchor=true` | REFUSED: which end is joined, which stands on the run, both points |
| | *`CONNECT_AIR_TERMINALS`, version 8* | |
| **WA17** | Two fixtures to a sanitary main, `slope=1%`; then `FIT_MEP_JOINTS`, `toleranceMm=5` | Each arm falls to the main; every tee and elbow in, the fall kept |
| **WA18** | WA17 again | NOTHING CHANGED, 2 already connected |
| **WA19** | *Must be refused:* the same with a domestic cold water main; with a vent | REFUSED by the system's name, nothing drawn |
| **WA20** | Sprinklers alone to a main, `slope` left out | Counted as sprinklers, no word of a duct |
| | *A mass type* | |
| **WA21** | *Must be refused:* the type of a mass to `CREATE_CURTAIN_SYSTEM` 3 and to `CREATE_MASS_FLOORS` 3 | REFUSED by the type's name, nothing made |
| | *`DIMENSION_ELEMENT_FACES`, version 5, and `DIMENSION_ROOMS`, version 6* | |
| **WA22** | The four outer walls of a plan, `stringSide=outside`, one with a partition at its middle | All four strings outside |
| **WA23** | `withOverall=true` over two references | One string, and why |
| **WA24** | A wall that meets another at its end | *measured to its own end faces* |
| **WA25** | Two rooms side by side, `DIMENSION_ROOMS` | Each string inside its room, and said |
| **WA26** | *Must be refused:* its string asked in the middle | REFUSED |
| | *`APPLY_VIEW_FILTER`, version 6* | |
| **WA27** | A filter with `solidFill`, `enabled` and `keepOtherSettings` left out | KEPT |
| | *Answers that name what they found* | |
| **WA31** | `TRACE_CONNECTIVITY` 3 on two ducts whose ends touch and are not joined, `tolerance=1` | *TOUCH AND ARE NOT JOINED*, both ids, the point in mm |
| **WA32** | `READ_ROOM_GEOMETRY` 4 on a plain room | `corners`: the outline, x,y in mm, as the walls stand |
| **WA33** | `DESCRIBE_ELEMENTS` 3 on a type | Its family and its name |
| **WA34** | WA31 with `start` one of the two, and on ducts that are joined | The same pair, once; no pair |
| **WA36** | WA32 on a room round a column, and one with a curved wall | *hole 1* with its corners; *curved through* and the point |
| **WA39** | *Must be refused:* `PLACE_FABRIC_REINFORCEMENT` 2 a second time on one slab | REFUSED with the reason |
| **WA40** | WA39 for two slabs, one free | KEPT for the free one, the other in `skipped` |
| | *`CHANGE_ELEMENT_TYPE`, version 5* | |
| **WA41** | A 300x200 duct joined at both ends, to a round duct type | *At 2 joined end(s)*, the ids, the sizes, *when the change is kept*. The `changed:` line counts the fittings it told of |
| **WA42** | A duct to another type of its own shape; a joined fitting to another type of its family | No word of a transition, and none added |
| | *`EXPORT_VIEWS_TO_DWG`, version 3, `EXPORT_SHEETS_TO_PDF`, version 5, `EXPORT_VIEWS_TO_CAD_FORMAT`, version 2* | |
| **WA43** | Two sheets and a plan to DWG, `fileNaming` left out; the two sheets to PDF, one file each | Each sheet's file *number - name*, the plan's its own name. The answer says it is the default and shows one name |
| **WA44** | *Must be refused:* a setup it does not have | REFUSED, naming the ones it has. No file |
| **WA50** | The two sheets to DWG, to PDF and to DGN with `fileNaming` *name - number*, then *name*, then *number* | The files are named so |
| **WA51** | Two sheets of one name, `fileNaming=name`, to DWG and to PDF | DWG: the number in front of both, and said. PDF: one file, the other sheet named with its number |
| **WA52** | *Must be refused:* `fileNaming=date`, all three | REFUSED with the four it takes, no file |
| **WA53** | *How do I issue these sheets* in a new chat | Heron asks once how the files are named, *number - name* first |
| | *`SELECT_TYPES`, version 2, `EDIT_TEXT_VALUES`, version 15, `CREATE_SECTION_VIEW`, version 3* | |
| **WA45** | `categories` Text Notes, Dimensions, Spot Elevations, Detail Items | The types of the Type Selector, *no category of their own* |
| **WA46** | *Must find none:* Rooms; then Walls | None, and why; the wall types as version 1 |
| **WA47** | *Must change nothing:* a word no note holds | *none of the N element(s)* |
| **WA48** | A duct, `look=along`; the same left out | The length across the paper, up is up; across the duct, as version 2 |
| **WA49** | *Must be refused:* `look=sideways`; then a riser, *along* | REFUSED, no view; the riser upright on the paper |

### Run on Revit 2024, 2026-12-28

Scratch project, the branch at e4810af1e.

| Check | Result |
|---|---|
| WA1, WA5, WA12, WA13, WA17, WA18, WA21, WA22, WA23, WA24, WA25, WA26, WA27, WA31, WA32, WA33, WA39 | PASS |
| WA6, WA7, WA8 | FAIL. Refused in the right words, but the strip was made and deleted, so the slab was counted as changed. Mended since: run again |
| WA41 | FAIL. The transitions came at the commit, after the read, and the answer said only the type changed. Mended since: run again |
| WA2, WA3, WA4, WA9, WA10, WA11, WA14, WA15, WA16, WA19, WA20, WA34, WA36, WA40, WA42 to WA53 | NOT RUN |
