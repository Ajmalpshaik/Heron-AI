# Needs checking — Group UV

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-12-28 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group UV - schedule filters by type, level and number, and answers that say what is so, repaired on 2026-12-28 - PARTLY RUN ON REVIT 2024 (2026-12-28)

**Tracked as GitHub issue [#2477](https://github.com/Ajmalpshaik/Heron-AI/issues/2477) since 2026-12-28** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** most of these were seen on Revit 2024 on 2026-12-27, two were found in the code beside them, and all were repaired
by a session with no Revit. What ran since is at the end. **Nothing here is a proof.**

**What was checked without Revit:** the cards compile for Revit 2020 to 2027, and most of their C# ran against a stand-in model
in the suites the rows name.

**Where:** a copy of one of Revit's own samples or a new scratch model, **never a real job model**. Revit 2024 first, UV7 on
Revit 2020. UV12 needs a scratch family.

**How the calls are written:** each line of `values` is one `name=value`. `[ ]` is what to fill in from the model. The first
seven are `revit_change` `SET_SCHEDULE_FILTERS` ([row 5b-2590](../fragment-issues/row-5b-2590.md)) with the schedule handed in, and
a wall schedule with Type, Family, Base Constraint and Length as columns does for them.

| ID | Do this | Pass looks like |
|---|---|---|
| ~~**UV1**~~ | **By type.** `filterAction=replace`, `filterFieldName=Type`, `matchType=equals`, `filterValue=[a type two walls or more have]` | Only those walls are left in the schedule, `appliedRules` reads the type's name back, and the Filter tab shows the same. Version 3 was refused here |
| ~~**UV2**~~ | **By level and by family.** The same with the level column and a level's name; then `filterFieldName=Family` with a family that has two types on walls in the model | Only that level. Then the walls of BOTH types. If only one type is left, a Family rule holds one type and the row needs that written |
| ~~**UV3**~~ | **By a number.** `filterFieldName=Length`, `matchType=is greater than`, `filterValue=3000`, in a project in millimetres; then `is less than` with `3 m` | The walls on that side of 3 m, counted by hand. `appliedRules` shows 3000 with the project's unit, never a figure in feet |
| ~~**UV4**~~ | **Equals on a number.** Two walls drawn to the same length by different steps, one typed and one trimmed to a grid; `matchType=equals` with the length the column shows. Then a length the column rounds, such as 3000.4 shown as 3000 | Both walls are listed. For the second, one sentence says how many show the same and hold another number, and which two rules catch them |
| ~~**UV5**~~ | **A rule that is there.** `filterAction=add` with a rule the schedule has already; then with another | The first: NOTHING CHANGED, `alreadyThere` with its number, no Undo entry. The second is added and the first is still there |
| ~~**UV6**~~ | **Must refuse.** `Type equals [a name nothing has]`; a type name that two families share; `Type is greater than [a type]`; `[the level column] contains 2`; `Length equals wide` | Each refused before Revit is asked, with the names near it, both as *family: type*, or what the column allows. The schedule's rules are the same after |
| **UV7** | **Revit 2020.** UV1, UV3 and the last of UV6 on a wall schedule in Revit 2020 | The same answers. This release has its own units calls, so a wrong scale would show here |
| ~~**UV8**~~ | **A word it does not count by.** `revit_read` `COUNT_BY_SPATIAL_CONTAINER` ([row 5b-2592](../fragment-issues/row-5b-2592.md)) on a few doors with `containerKind=building`; then `room` | REFUSED, with room, space and zone. Then the same counts as version 7 |
| ~~**UV9**~~ | **Layers By Category.** `revit_change` `REPLACE_MATERIAL` ([row 5b-2593](../fragment-issues/row-5b-2593.md)) with `dry_run=true` on a wall whose layers are all By Category, `findMaterial=[the material Object Styles gives to Walls]`; then on a wall that has the material in a layer | 0 layers, and a sentence naming the type, how many layers are By Category, and that the category shows this material. Then the layer is changed as before, with no such sentence |
| ~~**UV10**~~ | **A save, refused and made.** `revit_change` `SAVE_DOCUMENT` ([row 5b-2594](../fragment-issues/row-5b-2594.md)) on a scratch copy whose file is set to read-only in Windows; then with that taken off. Publish must be on | Both say first that a save was ASKED FOR. The first then reads NOT SAVED and the file's time has not moved; the second SAVED |
| **UV11** | **Which release.** `revit_change` `LOAD_FAMILY` ([row 5b-2595](../fragment-issues/row-5b-2595.md)) in Revit 2020 with a family saved in 2024; then in 2024 with a family of 2024 or older that is loaded already, `reload=false`; then one that is not loaded | The first is refused naming both releases, and nothing is loaded. The second never speaks of a newer Revit. The third is loaded |
| ~~**UV12**~~ | **The ends of a form.** `revit_change` `SET_FAMILY_FORM_ENDS` ([row 5b-2596](../fragment-issues/row-5b-2596.md)) in a scratch family with two types and one extrusion: `forms=[its id]`, `start=0`, `end=300` | The form is 300 high. The reply names the current type and says that the other 1 type was not looked at |
| ~~**UV13**~~ | **An area plan.** `revit_change` `CREATE_AREA_PLAN` ([row 5b-2597](../fragment-issues/row-5b-2597.md)) for a level with no area plan; then the two tools the reply names, as it names them | The view is made, and both tools run in it: boundaries, then areas |
| ~~**UV14**~~ | **Openings in Revit's words.** `revit_read` `SELECT_OPENINGS` ([row 5b-2598](../fragment-issues/row-5b-2598.md)) in a model with a shaft, a floor opening and a wall opening | The same elements as version 4, counted by plain names. No *OST_* anywhere in the reply |
| ~~**UV15**~~ | **A schematic's labels.** `revit_change` `DRAW_MEP_SCHEMATIC` ([row 5b-2598](../fragment-issues/row-5b-2598.md)) on one small duct system that has flows; look at the view | In the reply each label is on one line, its parts split by *" / "*. In the view each note still has its lines one under the other |
| ~~**UV16**~~ | **In the set already.** `revit_change` `UPDATE_SAVED_SET` ([row 5b-2599](../fragment-issues/row-5b-2599.md)), `mode=add`, with an element the saved set holds; then with one it does not hold | NOTHING CHANGED, and no Undo entry. Then KEPT, 1 changed, and the set holds one more |
| **UV17** | **One kind of room.** The building load run ([row 5b-2591](../fragment-issues/row-5b-2591.md)) on a model with Spaces numbered P1 and P2, both named *Office*; then on one where the answers for *Office P* were saved before | *Office* is asked about once, for both. The saved answers are still used |

### Run on Revit 2024, 2026-12-28

By the parent session through Heron, on scratch models, at db6d3b3e9; UV14 again at 7703f2cc5.

`SET_SCHEDULE_FILTERS` was numbered version 4 that day. It is version 5 since it was merged with the repair of
[row 5b-2571](../fragment-issues/row-5b-2571.md), which passed its own check, UU7 in [Group UU](group-uu.md). The two
together have run against the stand-in schedule only, not in Revit.

| ID | Result |
|---|---|
| UV1 | **PASS.** 5 rows, only that type |
| UV2 | **PASS.** The level by its name. The Family rule left walls of several types, so it takes the whole family |
| UV3 | **PASS.** Greater than 3000: 221 rows. Less than 3 m: 13 rows. Both read back in millimetres |
| UV4 | **Part, PASS.** Equal to the length the column shows: 90 rows. The rounded length, 3000.4: NOT RUN |
| UV5 | **PASS for the rules.** The second was added and the first is still there; the same rule again is named in `alreadyThere` and not added. The outcome line can still read KEPT: [row 5b-2603](../fragment-issues/row-5b-2603.md) |
| UV6 | **PASS.** Each was refused in the right words, and the rules were the same after each. The outcome line: row 5b-2603 |
| UV7 | NOT RUN: Revit 2020 |
| UV8 | **PASS,** both calls |
| UV9 | **PASS,** both calls, as dry runs |
| UV10 | **PASS.** Read-only file: ASKED FOR, then NOT SAVED, and the file's time did not move. Then SAVED |
| UV11 | **Part, PASS.** The second and the third. The first needs Revit 2020: NOT RUN |
| UV12 | **PASS.** 0 to 300, and *the family's other 1 type(s) were not looked at* |
| UV13 | **PASS.** The view, then 4 boundary lines and 1 area, by the names the reply gives |
| UV14 | **PASS, at the second run.** At db6d3b3e9 the kinds were in plain words, but the reply ended with another list, *-2000996: Shaft Openings*. That was taken out. Run again at 7703f2cc5: 14 openings, and no such list |
| UV15 | **PASS.** One line for each label in the reply, with *" / "*; in the view one under the other |
| UV16 | **PASS,** with `mode=replace`: NOTHING CHANGED on the element the set holds, KEPT for another |
| UV17 | NOT RUN: the scratch models have no Spaces numbered so |

### Later run, 2026-12-28, seventeenth batch

| ID | Result | Left |
|---|---|---|
| UV4 | **PASS**, the second half, on Revit 2024 at `42e758711`: a length of 3000 with a wall of 3000.4 shown as 3000 says another value shows the same and is not exactly that number, and gives the two rules to use | - |
