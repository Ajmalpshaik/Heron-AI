# Needs checking — Group VV

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group VV - a demolition taken back, an accessory at each point, metres for each size, and answers that open with what was asked, repaired on 2026-12-28 - PARTLY RUN ON REVIT 2024 (2026-12-28)

**Tracked as GitHub issue [#2684](https://github.com/Ajmalpshaik/Heron-AI/issues/2684) since 2026-12-28** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** everyday jobs on Revit 2024 showed a demolition that could not be taken back ([5b-3010](../fragment-issues/row-5b-3010.md)), two phases refused with no reason
([5b-3011](../fragment-issues/row-5b-3011.md)), pipes told as no room and not what they are ([5b-3012](../fragment-issues/row-5b-3012.md)), a duct through two walls that took a call and a sum for each
damper ([5b-3013](../fragment-issues/row-5b-3013.md)), a pressure report buried under systems with none ([5b-3014](../fragment-issues/row-5b-3014.md)), and metres for each size that came back in feet
([5b-3015](../fragment-issues/row-5b-3015.md), [5b-3016](../fragment-issues/row-5b-3016.md)). All repaired by a session with no Revit.

**What was checked without Revit:** the C# compiles for Revit 2020 to 2027. `tests/test_phases_and_losses_run.py`,
`tests/test_open_ends_and_rooms_run.py`, `tests/test_through_pair.py` and `tests/test_metres_per_size_run.py` run the cards' own C# against a
stand-in, and fail on the cards before. **Nothing here is a proof.**

**Where:** a scratch project, nothing saved. Every change through `revit_change` with one Undo after it. *REFUSED*, *KEPT* and *ANSWERED* are the
word the answer opens with. Revit 2024 first, then 2020.

| ID | Do this | Pass looks like |
|---|---|---|
| | *`SET_ELEMENT_PHASE`, version 4* | |
| **VV1** | Two walls created in Existing, one demolished in New Construction. `whichPhase=not demolished`, no phase given | `changed` 1, `alreadySet` 1. Phase Demolished reads None on both |
| **VV2** | *Must be refused:* the same words with a phase given | REFUSED, *takes no phase*. Nothing changed |
| **VV3** | *Must be refused:* a wall created in New Construction, demolished in Existing | REFUSED, with both phases by name and which comes after |
| **VV4** | *Must be refused:* in a model with three phases, a wall demolished in the second, created in the third | REFUSED, with both phases by name and which comes before |
| **VV5** | A wall created in New Construction, demolished in New Construction | **Write down** whether Revit takes the same phase for both |
| | *`DIMENSION_ROOMS`, version 5* | |
| **VV6** | *Must be refused:* pipes and no room | REFUSED, with how many pipes, nothing made |
| **VV7** | One room, two pipes and a wall | Both sizes of the room, and a line that names what was left out |
| | *`PLACE_ACCESSORY_ON_RUN`, version 10* | |
| **VV8** | One duct through two walls, `points` the two wall centres, the further one first | Two placed, three pieces of duct, all four ends joined, each accessory's middle at its wall's centre |
| **VV9** | Three points, one of them 700 mm beside the duct | Two placed. The third named with its distance |
| **VV10** | *Must be refused:* points and a fraction; then neither | REFUSED twice, the duct whole |
| **VV11** | *Must be refused:* walls and no duct or pipe | REFUSED, with what was handed in |
| **VV12** | A fraction on one duct | As version 9 |
| **VV13** | Two points on a pipe falling 1 in 100 | Both placed, joined, and how far each stands from its point |
| | *`DISTRIBUTE_ALONG_RUN`, version 4* | |
| **VV14** | Accessories along a sloped pipe that has a reference level | Each on that level, at its own height on the slope |
| | *`REPORT_MEP_PRESSURE_DROP`, version 6* | |
| **VV15** | A model with many small systems, no name given | The systems with a pressure first, the highest at the top, then one line for the rest |
| **VV16** | A name no system has; then one of the systems with no critical path by its name | The name said plainly. Then its sections |
| **VV17** | `criticalPathTotals` of VV15 | One line for each system with a pressure, and one *and N with no critical path* |
| | *`MEASURE_RUN_QUANTITIES`, version 3* | |
| **VV18** | Pipes: 25 mm of 6000 and 3000, 50 mm of 4000, 100 mm of 2000 and 2500. `groupBy=Size` | `findings`: total 17.50 m, 25 mm 9.00 m in 2 pieces, 100 mm 4.50 m in 2, 50 mm 4.00 m in 1 |
| **VV19** | Ducts, `groupBy=Size`; then `measure=area` as well | Metres, then square metres, as a Revit schedule totals them. `quantitiesM2` filled, `quantitiesMm` empty |
| **VV20** | `groupBy` *Size, System Type*; then *Type Name, Level* | A line for each pair. The pieces add up to what was handed in |
| **VV21** | The pipes and an elbow, `groupBy=Size` | Six pieces, the elbow with *no length*, the same total |
| **VV22** | *Must be refused:* `groupBy=Sizze` | REFUSED, with the near names. Nothing measured |
| **VV23** | No `groupBy` | The numbers of version 2, and `quantitiesAre` says FEET |
| | *`GROUP_AND_COUNT`, version 3* | |
| **VV24** | Sizes read, then lengths measured, then this, each naming the call before | Each total in the project's unit with metres beside it. `totals` as it was |
| **VV25** | Sizes read, then this | The counts, and no totals |
| | *Revit 2020* | |
| **VV26** | VV1, VV6, VV8, VV15, VV18 and VV24 on Revit 2020 | The same |

### Run on Revit 2024, 2026-12-28

By the parent session through Heron, in a scratch project, at d685155ce; VV17 to VV25 at f68a74625. Each change was taken back. After that only the
words these cards are found by moved, and no C#. Revit 2020: NOT RUN.

| ID | Result |
|---|---|
| VV1 | **PASS** |
| VV2 | **PASS** |
| VV3 | **PASS** |
| VV4 | NOT RUN. The model has two phases |
| VV5 | Revit takes the same phase for both: `changed` 1 |
| VV6 | **PASS** |
| VV7 | **PASS** |
| VV8 | **PASS.** Two fire dampers 500 by 300, each with its middle on its wall's centre, all four ends joined |
| VV9 | **PASS** |
| VV10 | **PASS,** both |
| VV11 | **PASS** |
| VV12 | NOT RUN |
| VV13 | **PASS.** Two 80 mm valves, 0 and 0.4 mm from their points |
| VV14 | **PASS.** Three valves at 2990, 2960 and 2930, all on the pipe's level |
| VV15 | **PASS.** 349 systems, the two with a pressure first |
| VV16 | **PASS** for the name no system has. One by its name: NOT RUN |
| VV17 | **PASS.** The two with a pressure, and *and 347 with no critical path* |
| VV18 | **PASS.** 17.50 m, and 9.00, 4.50 and 4.00 m |
| VV19 | **PASS,** both: 12.30 m, then 11.07 m² |
| VV20 | **PASS,** both |
| VV21 | **PASS.** The elbow with *no length* |
| VV22 | **PASS.** REFUSED, naming *Overall Size* and *Size* |
| VV23 | **PASS** |
| VV24 | **PASS.** *9000 mm (9.00 m), 2 pieces* for the 25 mm; `totals` still in feet |
| VV25 | **PASS** |
| VV26 | NOT RUN |
