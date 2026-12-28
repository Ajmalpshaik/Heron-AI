# Needs checking — Group VH

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-12-27 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group VH - couplers, walls by face, keynotes, and refusals that read as refused, repaired on 2026-12-28 - PARTLY RUN ON REVIT 2024 (2026-12-28)

**Tracked as GitHub issue [#2552](https://github.com/Ajmalpshaik/Heron-AI/issues/2552) since 2026-12-28** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** each was seen on Revit 2024 on 2026-12-28, on a scratch model, or found in the code beside one that was, and repaired the
same day by a session with no Revit. What ran since is at the end. **Nothing here is a proof.**

**What was checked without Revit:** the cards compile for Revit 2020 to 2027.
[`tests/test_placed_once.py`](../../tests/test_placed_once.py) runs the C# of the coupler, wall, keynote, title line, tag and
underlay tools against a stand-in model. [`tests/test_said_no.py`](../../tests/test_said_no.py) runs the server's own reading of a refusal on every
card changed.

**Where:** a copy of one of Revit's own samples or a new scratch model, **never a real job model**. Revit 2024 first.

**How the calls are written:** `[ ]` is what to fill in from the model. A length is in millimetres. **`expect_from`** means: select
the elements in Revit first, or find them with the read named, and pass that read's id.

| ID | Do this | Pass looks like |
|---|---|---|
| **VH1** | **The end asked, once.** `revit_change` `PLACE_REBAR_COUPLERS` ([row 5b-2740](../fragment-issues/row-5b-2740.md)) on one set of straight bars in a beam: `couplerType=[a loaded type for that bar size]`, `barEnd=end`. Look which end carries it. Then the very same call | First: KEPT, `placed` 1, the coupler's id, and it stands at the bar's End as it was. No *does not read back*. Second: **either** NOTHING CHANGED with *already has coupler* and that id, **or**, if Revit turned the whole bar round, one at the other end with a line that the first end already carries that id. Write down which. Never one made and called missing |
| **VH2** | **Both ends.** The same on another set, `barEnd=both`; then the same call again | KEPT, `placed` 2, one at each end. Again: NOTHING CHANGED, both named. Never two on one end |
| **VH3** | **The wrong size.** The same on a set with no coupler, `couplerType=[a type for a much larger bar]`, `barEnd=end` ([row 5b-2741](../fragment-issues/row-5b-2741.md)) | REFUSED: *made for another bar size*, and which size each loaded type is for. 0 elements modified |
| **VH4** | **A coupler family with no types.** In a model whose only coupler family has no types (delete them in the Project Browser): the same call ([row 5b-2742](../fragment-issues/row-5b-2742.md)) | REFUSED: the family by name, *NO TYPES*, and `LOAD_FAMILY` with `reload=true` |
| **VH5** | **Walls by face, twice.** `revit_change` `CREATE_WALLS_BY_FACE` ([row 5b-2743](../fragment-issues/row-5b-2743.md)) on a box mass: `wallType=Generic - 200mm`. The very same call again. Then with `wallType=[another basic wall type]` | KEPT, 4 made. NOTHING CHANGED, 0 made, the 4 walls named. REFUSED, 0 made, the 4 walls named with the type they have. Four walls in the model at the end |
| **VH6** | **One bare face.** Delete one of the four walls, then the last call again | KEPT, 1 made, on the bare face; the other 3 named |
| **VH7** | **A keynote file Revit cannot read.** On a scratch model whose keynotes work, `revit_change` `LOAD_KEYNOTE_FILE` ([row 5b-2745](../fragment-issues/row-5b-2745.md)): `filePath=[the full path of a file of three keynote lines saved with LF line ends]` | REFUSED: the first lines, *LF only*, Windows line ends, and *were put back* with their count. Keynoting Settings shows the file it had, and View lists the entries. If it says *DO NOT READ BACK*, press Undo and write that down |
| **VH8** | **The same three lines with Windows line ends.** | KEPT, `entriesAfter` 3, and first of all *FEWER KEYNOTES THAN BEFORE* with both counts |
| **VH9** | **An export setup that exists.** `revit_change` `MANAGE_EXPORT_SETUPS` ([row 5b-2746](../fragment-issues/row-5b-2746.md)): `mode=create`, `setupName=[a DWG setup the model has]`, `kind=dwg` | REFUSED with the reason, not KEPT |
| **VH10** | **The six seen** ([row 5b-2744](../fragment-issues/row-5b-2744.md)), each through `revit_change`. `SET_VIEW_TEMPLATE_CONTROL`: `template=[a view template]`, `parameterNames=No Such Setting`, `include=true`. `SET_VIEWPORT_TITLE_LINE`: `sheetNumbers=A999`, `lengthMm=80` | REFUSED: the setting named. REFUSED: *No sheet is numbered A999* |
| **VH11** | `SET_MASS_FLOOR_USAGE` on a mass: `usage=Level 99=Office`. `SET_REFERENCE_PLANE_LENGTH` on a wall: `lengthMm=5000`. `SET_FLOOR_SPAN_DIRECTION` on a floor with Structural not ticked: `angleDegrees=90` | REFUSED each: Level 99 and the levels there are; the wall's id, *not a reference plane*; the floor, and Structural in its Properties |
| **VH12** | `PLACE_STRUCTURAL_LOADS` on a beam with no analytical element, Revit 2023 or later: `kind=line`, `loadCase=[a load case]`, `value=5` | REFUSED, naming `CREATE_ANALYTICAL_ELEMENTS` |
| **VH13** | **One no from each kind.** `OPEN_VIEW` through `revit_show`: `viewName=no such view`. `REMOVE_TAGS` on a duct. `SET_PARTS_EXCLUDED` on a wall. `CREATE_WORKSET` in a model that is not workshared: `worksetNames=Heron` (Admin on). `CONVERT_MEP_PLACEHOLDERS` on a wall | REFUSED each, with the reason in words and nothing changed |
| **VH14** | **A yes is still a yes.** The same tools with a call that works: `SET_VIEWPORT_TITLE_LINE` on a sheet that exists, `OPEN_VIEW` with a real view's name, `REMOVE_TAGS` on one tag, `CREATE_WORKSET` with a new name | KEPT, or the view opens. Never REFUSED |
| **VH15** | **Already so is not a no.** The `SET_VIEWPORT_TITLE_LINE` and `SET_FLOOR_SPAN_DIRECTION` calls that worked, a second time | NOTHING CHANGED, not REFUSED |
| **VH16** | **The same underlay, twice.** `revit_change` `SET_VIEW_UNDERLAY` version 4 ([row 5b-2747](../fragment-issues/row-5b-2747.md)): `views=[a floor plan]`, `baseLevel=[ ]`, `topLevel=[ ]`; the very same call again; then with `lookingDown=false`; then both levels left out, twice | KEPT with `changed` 1. NOTHING CHANGED, the plan named as having this underlay already. KEPT. KEPT, then NOTHING CHANGED |

**The other cards of row 5b-2744** each have their own no as the first negative case in their `tests/cases.yaml`, marked with this
group. Each card is DRAFT until its own cases are run.

### What ran on Revit 2024, 2026-12-28

Through Heron on a scratch model, by the session that has Revit, on commit 0a00b9533 unless the row says another.

| ID | Result |
|---|---|
| VH1 | **PASS.** KEPT, the coupler at the end asked, and *Revit now calls that end ... its Start, not its End*. The same call again: KEPT, one at the other end, with the line that the other end already carries the first, *check that this is the end you mean*. A third time: NOTHING CHANGED. **So Revit turns the bar's centre line round too**, and a second call for `end` is the other place |
| VH2 | **PASS.** One at each end; again NOTHING CHANGED, both named |
| VH3 | **PASS.** A coupler for 57M on a 16M bar: REFUSED, 0 modified, the ten loaded types each with its bar size |
| VH4 | NOT RUN, the family in the model has its types now |
| VH5 | **PASS.** 4 walls; again NOTHING CHANGED; another type REFUSED, naming the 4 |
| VH6 | **PASS.** One deleted, 1 made, *3 face(s) already carry* |
| VH7 | **PASS.** REFUSED, *were put back: 1 entries*, and the settings unchanged. **So taking the step back does restore the keynote table** |
| VH8 | **PASS.** 3 entries loaded. The FEWER line was seen on a load that went from 3 to 1 |
| VH9 | **PASS** |
| VH10 | **PASS,** both |
| VH11 | **PASS,** all three |
| VH12 | **PASS on a wall,** `CREATE_ANALYTICAL_ELEMENTS` named. A beam: NOT RUN |
| VH13 | **PASS,** all five |
| VH14 | **PASS for the title line and the tag.** `OPEN_VIEW` and `CREATE_WORKSET` with a call that works: NOT RUN |
| VH15 | **PASS for the title line.** The span direction: NOT RUN, the model has no structural deck |
| VH16 | **THE FAULT WAS THERE** at version 3: the same base and top asked twice read KEPT both times, the second with `changed` 1. **PASS at version 4,** at 277951e25: KEPT, then NOTHING CHANGED with the view named; looking up instead KEPT, and again NOTHING CHANGED. Both levels left out, twice: NOT RUN |
