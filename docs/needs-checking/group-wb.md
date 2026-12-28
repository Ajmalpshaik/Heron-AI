# Needs checking — Group WB

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group WB - a run that looks first, an analytical member from its beam, a partition with no name, a stair given whole, and noes that read as a no, repaired on 2026-12-28 - NOT RUN

**Tracked as GitHub issue [#2756](https://github.com/Ajmalpshaik/Heron-AI/issues/2756) since 2026-12-28** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** everyday jobs on Revit 2024 on 2026-12-28 showed what is in rows [5b-3150](../fragment-issues/row-5b-3150.md) to
[5b-3161](../fragment-issues/row-5b-3161.md) and [5b-3073](../fragment-issues/row-5b-3073.md); [row 5b-3164](../fragment-issues/row-5b-3164.md)
was read in the code. All repaired by a session that did not touch Revit.

**What was checked without Revit:** the C# compiles, and the suites named in each row run the cards' own C# against a stand-in, or read
it, and fail on the cards before. **Nothing here is a proof.**

**Where:** a scratch project, nothing saved. Every change through `revit_change` with one Undo after it. *REFUSED*, *NOTHING CHANGED*, *KEPT*
and *ANSWERED* are the word the answer opens with. Revit 2024 first, then WB34 to WB36.

**Never send `evenIfFarApart=true` to a model that reaches far.** It is what took all the memory, and it cannot be stopped.

| ID | Do this | Pass looks like |
|---|---|---|
| | *`CREATE_ENERGY_MODEL`, version 2* | |
| **WB1** | *Must be refused:* a wall at the origin and one 600 m from it, nothing else, `evenIfFarApart` left out | REFUSED at once, *reach ... m from end to end*, both walls by name, id and place, `evenIfFarApart=true` named. No energy model |
| **WB2** | One small closed building with a room | KEPT as before; the report says how far what it is built from reaches |
| **WB3** | *Must be refused:* the model whose parts stand far apart, as it is | REFUSED within seconds. **Stop there** |
| **WB4** | `RUN_HEATING_COOLING_LOADS` 3, **Revit 2027 only**: WB1's two walls beside a building with a space | REFUSED at once in the same words; no report view |
| | *`CREATE_ANALYTICAL_ELEMENTS`, version 2, and the two that send there* | |
| **WB5** | A beam, a column, a straight wall and a floor with a hole, none with an analytical element, selected; `kind` and `points` left out | KEPT, created 4: members on the beam and the column, panels on the wall and the floor's top, one hole. `REPORT_ANALYTICAL_MODEL` shows each tied |
| **WB6** | *Must be refused:* WB5 again on the same four; then a curtain wall and a duct | REFUSED both times: each of the four has one already; then both named with why |
| **WB7** | `kind=member` and two typed points. *Must be refused:* `kind=panel`, `points=0,0,0; 6,0,0; 6,4,0` ([row 5b-2651](../fragment-issues/row-5b-2651.md)) | One member, tied to nothing, as version 1. Then REFUSED: under 300 mm every way, *looks like METRES* |
| **WB8** | `PLACE_STRUCTURAL_LOADS` 3 on a beam with no analytical member; do what its refusal says; the same load again | REFUSED naming `CREATE_ANALYTICAL_ELEMENTS`, *selected, no points*; then the load is placed |
| **WB9** | *Must change nothing:* `ASSOCIATE_ANALYTICAL_ELEMENTS` 2 on a beam and a loose member, asked to keep | NOTHING CHANGED, and why: Revit counts no element in a tie alone. The two ways left are named |
| | *`COPY_FILLED_REGION_TYPE`, version 2* | |
| **WB10** | A project with one small region of a type drawn, a new Detail Item family in front | KEPT; the type in the family with its pattern, and no region left there |
| **WB11** | *Must be refused:* a type no region is drawn of | REFUSED, draw one small region first; the types that are drawn are named |
| **WB12** | *Must be refused:* a Generic Model family in front | REFUSED: a 3D family keeps no filled region type; a Detail Item family is the way |
| | *`EDIT_REBAR_NUMBERING`, version 2* | |
| **WB13** | Bars with no partition: `action=start`, `partition=(no partition name)`, `startAt=50`; Undo; the same with `none` | Changed each time, the numbers from 50 |
| **WB14** | *Must be refused:* `partition=No such partition` | REFUSED with the partitions the model has |
| | *`ADD_STAIRS_LANDING`, version 2* | |
| **WB15** | A stair of two runs whose landing was deleted, the stair alone selected | KEPT, one landing between the two runs |
| **WB16** | *Must be refused:* a stair that has its landing | REFUSED, each run by id and height, the landings counted |
| | *`WRITE_ELEMENT_PARAMETERS`, version 14* | |
| **WB17** | An air terminal on a duct system, *Flow*, *150 L/s* | KEPT, written 1, `snapped` empty. Read again in a call of its own: 150 L/s |
| **WB18** | A pipe, *Diameter*, *77 mm* | In `snapped`, with the size Revit holds |
| **WB19** | *Must be refused:* a plan whose view template holds *Phase Filter*, given another phase filter | REFUSED naming the template, its id and three ways out. The view as it was |
| | *Named, looked at first, and not twice* | |
| **WB20** | `CREATE_ASSEMBLY_VIEWS` 3 on an assembly with no views, part list and takeoff on | `findings` has each view, the part list and the takeoff by name and id |
| **WB21** | *Must be refused:* `EDIT_TOPOSOLID` 6, *split*, on a toposolid that holds a subdivision | REFUSED before anything is made, the subdivision's id, *split first and subdivide after* |
| **WB22** | WB21 with a second toposolid that holds none | That one split and kept; the first as it was |
| **WB23** | `LOCK_NESTED_FAMILY_TO_PLANES` 6 twice on the same nested family in a scratch family | KEPT, then NOTHING CHANGED with the sides in `alreadyLocked`. One lock on each side |
| | *In the Family Editor* | |
| **WB24** | `REPORT_FAMILY_CONNECTORS` 4 on Revit's own *M_Coupling - Generic* | Both rows say *radius <- Nominal Radius* |
| **WB25** | `ADD_FAMILY_PARAMETERS` 6: *Pipe Size* in a scratch pipe fitting, *Duct Size* in a duct fitting. *Must be refused:* the kind *Pipe Sizes* | Added, under Dimensions; `ADD_FAMILY_CONNECTOR` takes it. Then REFUSED with the kinds there are, or taken as Pipe Size: write down which |
| | *Noes that read as a no* | |
| **WB26** | *Must be refused:* `SELECT_FROM_SAVED_SET` 2, a name no set has; then a set that is there | REFUSED with the sets the model has; then ANSWERED as before |
| **WB27** | *Must be refused:* `PLACE_REBAR_BENDING_DETAIL` 2, one set of ten, `barNumber=40` | REFUSED with that reason |
| **WB28** | *Must be refused:* `CONVERT_TO_FLEX_DUCT` 3, one duct of 800, `maxLengthMm=600`; then with no limit | REFUSED with the duct's own reason; then converted as before |
| **WB29** | `SET_DEFAULT_TYPE` 2, the type that is the default already | NOTHING CHANGED |
| **WB30** | *Must be refused:* `PLACE_MULTI_REBAR_ANNOTATION` 2 in a model with no such type | REFUSED: the model has none, and how one is made |
| | *Lines, and the storey above* | |
| **WB31** | `LIST_CATEGORIES` 5, `categories=Lines`, beside Manage > Line Styles; then *<Stair/Ramp Sketch: Riser>* alone. *Must find none:* *<No such style>* | Every line style of the window, each once, and those Revit leaves out counted; one row; no row and the nearest names |
| **WB32** | `ASSIGN_LOCATION_DATA` 8: a room 2438 high, a second level 19 mm above its own, a diffuser over the room at 3000, the next floor at 4000 | Written; `findings` names the low level as passed by |
| **WB33** | *Must not be written:* a diffuser over the same room at 4300 | Not written, named as above the storey |
| | *Revit 2020* | |
| **WB34** | WB1, WB13, WB17 and WB19 on Revit 2020 | The same |
| **WB35** | WB24, WB25 and WB31 on Revit 2020 | The same |
| **WB36** | *Must be refused:* WB26, WB28 and WB33 on Revit 2020 | The same |
