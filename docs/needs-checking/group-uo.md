# Needs checking — Group UO

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-12-27 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group UO - placing tools that changed a project they placed nothing in, and reports with no units, repaired on 2026-12-27 - PARTLY RUN ON REVIT 2024 (2026-12-27)

**Tracked as GitHub issue [#2413](https://github.com/Ajmalpshaik/Heron-AI/issues/2413) since 2026-12-27** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** each was seen in a real Revit 2024 and repaired the same day by a session with no Revit. What ran since is at the
end. **Nothing here is a proof.**

**Where:** **a new scratch model only, never a real job model.** Revit 2024 first; UO7's floor symbols need Revit 2025 or later.
For UO1, UO2 and UO9 use a copy of Revit's own HVAC sample.

**How the calls are written:** each line of `values` is one `name=value`. `[ ]` is what to fill in from the scratch model.

| ID | Do this | Pass looks like |
|---|---|---|
| **UO1** | **What the fan has to overcome.** `revit_read` `REPORT_MEP_PRESSURE_DROP` ([row 5b-2480](../fragment-issues/row-5b-2480.md)): one supply system by its name; `systemNameContains=zzz`; then left out, on a model of more than ten systems | L/s, m/s, Pa and Pa/m, each with Revit's own number in brackets; the loss of one section agrees with the duct's own properties. `zzz`: no name holds it, and some of the names there are. Left out: *Highest critical path totals* first, falling; a system with none says so and not 0 |
| ~~**UO2**~~ | **How many kilos.** `REPORT_DUCT_WEIGHT` ([row 5b-2485](../fragment-issues/row-5b-2485.md)) on three ducts and one flex duct | Three weights to a gram, one sentence with the total in kg, the flex duct not weighed, fittings not in it |
| **UO3** | **A mesh sheet in a slab that never held one.** `PLACE_FABRIC_SHEET` ([row 5b-2482](../fragment-issues/row-5b-2482.md)), a new structural slab for each call: the middle of a large one; 500 mm from an edge; a point far outside, and then a good point in the same slab; the middle of a slab shorter than the sheet. Repeat the last | Placed at the first call, centred on the point. Near the edge and in the short slab: *CUT BY THE EDGE OF THE HOST* with the size left, and nothing in `readBackWrong`. **Must refuse** the point outside, with nothing changed. The repeat: already there, by its id |
| **UO4** | **Along a line.** `PLACE_LINE_BASED_FAMILY` ([row 5b-2483](../fragment-issues/row-5b-2483.md)): a beam with and without `structuralType`; a line-based generic model on a level, from a line at another height, and from a line that rises; a line-based detail item with and without a view; a family that is placed at a point | Placed with both ends on the line, on the level or in the view. **Must refuse,** with nothing changed: the beam with no `structuralType`, the line that rises, the detail item with no view, the family of another kind, which names the tool for it |
| **UO5** | **Three points or two.** `PLACE_ADAPTIVE_COMPONENTS` ([row 5b-2484](../fragment-issues/row-5b-2484.md)), a family of three points: three good ones; two; three in one place; three of which two meet | One placed. **Must refuse** the second and the third with nothing changed. The last is placed, and it says which two meet |
| ~~**UO6**~~ | **Nothing placed, nothing changed** ([row 5b-2486](../fragment-issues/row-5b-2486.md)). A type only just loaded and never used, for each: `PLACE_HOSTED_FAMILY`, a door at a point far from any wall, then on a wall; `PLACE_ACCESSORY_ON_RUN`, a damper on a duct with a tap at that place, then on a plain duct | The first call of each places nothing, says why, and Revit's Undo list has nothing new. The second places it as before |
| **UO7** | **Symbols and arrows** ([row 5b-2486](../fragment-issues/row-5b-2486.md)). A type only just loaded, for each: `PLACE_FLOW_ARROWS` on walls, on ducts with no flow, then on a duct with flow, and on one whose far end is open ([row 5b-2487](../fragment-issues/row-5b-2487.md)), then the same call again in the same view ([row 5b-2489](../fragment-issues/row-5b-2489.md)); `PLACE_REINFORCEMENT_SYMBOLS` on a wall, then on an area reinforcement; `PLACE_SPAN_DIRECTION_SYMBOLS` on a floor that is not structural, then on one that is | As UO6. The ducts with no flow are said in words, with what to do. The second call of the arrows places none, says how many are already there, and changes nothing |
| ~~**UO8**~~ | **One floor, not two.** `CREATE_FROM_ROOM_BOUNDARIES` (issue #2395): a room, the same call again, then with `evenIfThere=true`; two rooms of which one is done; a ceiling at 2700, the same type at 2400, then 2700 again; a room half over a floor drawn by hand | One floor. **Must refuse** the second call, naming the room and the floor's id, with nothing changed. With `evenIfThere` a second is built. Only the room that has none gets one. Another height is built |
| **UO9** | **Every view's filters, without the wait.** `revit_read` `REPORT_VIEW_FILTERS` (issue #2195) on a model just opened: `viewName=*` with `detail=brief`; one view by its name; `viewName=*` with `detail=full` | The first is quick and says once that what each filter catches is not counted. The second counts. The third ends by itself: past 20 seconds the views that are left say *catches not counted, time*, and a finding names them |
| **UO10** | **One long text** ([row 5b-2488](../fragment-issues/row-5b-2488.md)), on Revit's own samples. `revit_read` `REPORT_MODEL_GEOMETRY`, then `REPORT_SPACE_ENVELOPE`, then `MEASURE_ELEMENT_VOLUME` on many elements. **Then the tools that read those texts:** `revit_building_loads`, and `revit_model_dashboard` with `view3d=true` | `geometryJson` and `takeoffJson` show how they start, their length and which tool reads them whole. The volumes are lines, the last one whole, with how many are left. The loads and the 3D view open as they did before, complete |
| **UO11** | **The whole reply** ([row 5b-2444](../fragment-issues/row-5b-2444.md)). `revit_read` `REPORT_CONNECTORS` on every conduit of Revit's electrical sample, then on its panels | About 60,000 characters or less, where it was 396,522 and 196,920. Every finding and every refusal is there, and each table that is cut says how many are left |
| ~~**UO12**~~ | **A single element or setting.** `revit_read` `FILTER_ELEMENTS_BY_CATEGORY` with `category=Ducts`; `revit_change` `OFFSET_MEP_SECTION` with `dry_run=true` | No line `category BuiltInCategory` or `curve Duct`; one line at the end names them as not printed |

### Run on Revit 2024, 2026-12-27

By the parent session through Heron: a scratch project, and a copy of Revit's own HVAC sample for UO1, UO2, UO7 and UO9. A check not named here has not
run.

| ID | Result | Left |
|---|---|---|
| UO1 | **Part, PASS.** One section read 338.668 Pa and 1649.578 Pa/m; the duct's own properties, 1.36 in-wg and 202.05 in-wg/100ft, are 338.4 and 1649.6. *zzz*, *all*, the name left out and a system with no critical path read right. All 152 systems: the ten highest are said first, from 65.6 Pa down | |
| UO2 | **PASS.** 0.937, 0.309 and 18.887 kg, 20.13 kg in all | a flex duct among them |
| UO3 | **PASS, after a FAIL.** At `003993584` a slab that never held a sheet refused every point, five calls on two slabs. Repaired, and at `cf654592d` on fresh slabs: the middle of a large slab, placed at the first call on the point asked; 500 mm from an edge, 3510 x 1829 mm of the sheet left; a 6096 mm sheet in a 6000 mm slab, centred as asked, 5924 x 1829 left; the same call again, already there; a point far outside, refused with nothing changed | the height written for a cut sheet's centre reads 6 mm more than the *already there* line gives; the place in plan is right |
| UO4 | **PASS,** nine calls, the detail item in a plan and in a section, every refusal with nothing changed | a family document; a line that is not straight |
| UO5 | **PASS,** four calls | |
| UO6 | **Part, PASS.** A window far from any wall: nothing placed, nothing changed; on a wall: placed, sill as asked. A damper refused at the very end of a duct with nothing changed, and placed at its middle | types known never to have been used; a run with a tap |
| UO7 | **Part, PASS.** Arrows on walls and on two ducts with no flow, and the reinforcement symbol on a wall: nothing placed, nothing changed. The ducts with no flow were not said in words at first; the sentence was added, and read on both and on a wall. 191 ducts of the HVAC sample at 2000 mm: 11 arrows, 126 with no direction, 6 straight at the reader, 50 too short, each said. Version 4 in the same view: 12 arrows, 11 ducts that know the way at one end only with branches that do not settle the other, 114 with no direction. It laid them on the 11 already there, which version 5 repairs: all 1,053 ducts of the plan, 64 placed and 12 already there; again, none placed, 76 already there, nothing changed; one arrow turned by 180 degrees, that one named, and by version 6 also where a right one lies on it. Both laid arrows for ducts of other levels; version 7 on the same ducts in a clean copy of the plan: 12 placed, 872 not shown, again none placed and nothing changed, three ducts of another level refused, an elevation 45 placed | the arrows in a section ([row 5b-2490](../fragment-issues/row-5b-2490.md)); the one arrow that a single known end gave, against the system; a reinforcement; the floor symbols |
| UO8 | **PASS,** all but the last | a room half over a floor drawn by hand |
| UO9 | **PASS.** 33 views. Every view in brief 1.9 s, where version 9 took 17.9; one view 2.1 s, counted; every view in full 20.9 s, and five views named as not counted | |
| UO10 | **PASS,** Revit's plumbing sample, 18,250 elements. `REPORT_MODEL_GEOMETRY` 2,657 characters, where it was 3,018,413; `REPORT_SPACE_ENVELOPE` 48,925, where it was 533,006; `MEASURE_ELEMENT_VOLUME` on 3,056 pipes 60,552, where it was 435,971. The building loads opened with all they need, the 3D view with 1,046 elements in 149,693 triangles | |
| UO11 | **Part, PASS.** `REPORT_CONNECTORS` on the same 3,056 pipes: 58,895 characters, each of five tables cut with its count | the electrical sample |
| UO12 | **Part, PASS.** `category` named on the one line, not printed as its class | a dry run of `OFFSET_MEP_SECTION` |

Nothing here signs or promotes anything.

### Run on Revit 2024, 2026-12-28, cards as on main `f8e4d65a5` unless the line says

Nothing is signed or promoted.

| ID | Result | Left |
|---|---|---|
| UO2 | **PASS.** Three ducts and one flex duct: *3 duct(s) weigh 1.07 kg in all. Fittings are not in it. NOT WEIGHED: 1 flex duct, which is not sheet metal.* It is also the flex-among-rigid case [row 5b-2340](../fragment-issues/row-5b-2340.md) waits for, in part, on version 2 | - |
| UO12 | **PASS**, both halves: no `category BuiltInCategory` and no `curve Duct` line; one line at the end names them as not printed | - |
| UO7 | **Part, PASS** (main `da5dcaaa2`), the arrows of a section: 1,053 ducts handed on, 1 arrow, 1,051 in `notShown`, 1 with no direction and said | the one arrow that a single known end gave, against the system; a reinforcement; the floor symbols |
| UO8 | **PASS**, complete (main `da5dcaaa2`): a room half over a floor is REFUSED, naming the floor and *covers 50% of it* | - |

### Later run on Revit 2024, 2026-12-28, main `60ce409fc`

Nothing is signed or promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UO9 | The call issue #2195 was opened for - `viewName=*`, `onlyCategory=Grids`, `detail=brief` - answers in **0.7 seconds**; it took 16. The long answer did not say that `detail=brief` is the quick way ([row 5b-2815](../fragment-issues/row-5b-2815.md), repaired the same day in version 11, look VF13) | |

### Run on Revit 2024, 2026-12-28, the night run

Main `a633f7717`, scratch models and Revit's own samples. Nothing is signed or
promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UO6 | **PASS**, complete, a door type loaded and never used: far from a wall nothing is placed and Revit counts no change; on the wall 1. A damper at a tap is refused, naming it; on a plain duct it is placed | - |

### Run on Revit 2024, 2026-12-28, thirteenth batch

Scratch models and copies of Revit's own samples. Each row names its commit. Nothing is signed
or promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UO7 | **Part, PASS** (main `a633f7717`; the reinforcement symbol's commit is not named). `PLACE_FLOW_ARROWS`, a type loaded and never used: a wall *takes no flow arrow*; a duct with no flow is said in words with what to do, nothing changed; a duct the plan does not show REFUSED; ducts with 235 L/s, both ends joined and one with an open far end ([row 5b-2487](../fragment-issues/row-5b-2487.md)): 3 arrows each; both again: none placed, *6 already there*, nothing changed ([row 5b-2489](../fragment-issues/row-5b-2489.md)). A 762 mm duct at 2000 spacing is *too short*, and a duct whose branches do not settle the way is said, with none drawn. A reinforcement symbol was placed on an area reinforcement, and a second call placed none | `PLACE_SPAN_DIRECTION_SYMBOLS`, NOT RUN: it needs Revit 2025 or later; the one arrow that a single known end gave, against the system |

### Run on Revit 2024, 2026-12-28, fifteenth batch

Scratch models and copies of Revit's own samples. Each row names its commit. Nothing is signed
or promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UO7 | **Part, PASS**, the reinforcement symbol (main `f1b95dd09`): on a wall none, named as not area, path or fabric reinforcement (the outcome reads NOTHING CHANGED); an area reinforcement in a floor plan that does not show it REFUSED; in a structural plan KEPT with a type named; again NOTHING CHANGED, already shows one; the floor that holds it named as not reinforcement | `PLACE_SPAN_DIRECTION_SYMBOLS`, which needs Revit 2025 or later; the one arrow that a single known end gave, against the system |
