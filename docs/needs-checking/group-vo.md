# Needs checking — Group VO

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group VO - the ceiling under a valve, what a 3D view hides, and the level of a valve, repaired on 2026-12-28 - PARTLY RUN ON REVIT 2024 (2026-12-28)

**Tracked as GitHub issue [#2616](https://github.com/Ajmalpshaik/Heron-AI/issues/2616) since 2026-12-28** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** a valve over a ceiling read *none over it* and one with no level had no height ([row 5b-2900](../fragment-issues/row-5b-2900.md),
[row 5b-2901](../fragment-issues/row-5b-2901.md)). A ray meets only what its 3D view shows, and three tools did not say so
([row 5b-2902](../fragment-issues/row-5b-2902.md), [row 5b-2903](../fragment-issues/row-5b-2903.md), [row 5b-2904](../fragment-issues/row-5b-2904.md)).
A valve placed on a pipe had no level ([row 5b-2905](../fragment-issues/row-5b-2905.md)), and a material's id was refused
([row 5b-2906](../fragment-issues/row-5b-2906.md)). All repaired by a session with no Revit.

**What was checked without Revit:** the C# compiles for Revit 2020 to 2027. `tests/test_ceiling_on_a_line.py` runs the lines that choose the
ceiling, the level, the view and the crop. `tests/test_through_pair.py` runs PLACE_ACCESSORY_ON_RUN whole against a stand-in. **Nothing here is a proof.**

**Where:** a scratch copy of a sample project, nothing saved. A ceiling at 2700 with a roof or a slab over it, levels at 0 and 3600. Every
change through `revit_change`, one Undo after each. Revit 2024 first, then 2020.

| ID | Do this | Pass looks like |
|---|---|---|
| | *Above a ceiling* - `CHECK_VALVE_ACCESSIBILITY`, `envelope=300`, `maxReachHeight=1800` | |
| **VO1** | **A valve at 3000 over the ceiling** | *CEILING: N mm below it*, with the type and id, *NEEDS AN ACCESS PANEL*; in `needAccessPanel`. N is from the middle of the valve's box |
| **VO2** | **The same over a Basic Ceiling,** which has no thickness | As VO1 |
| **VO3** | *Must not be named:* **a valve at 2000 under the ceiling** | *CEILING: none below it*, not in `needAccessPanel` |
| **VO4** | *Must not be named:* **a valve one storey up,** the slab between | As VO3 |
| **VO5** | **Many valves in one call,** then the 126 of UR16 | An answer for all inside the limit. **Write down** the time; version 4 took 2.5 s for the 126 |
| **VO6** | **A valve with no level of its own,** at 3000 | HEIGHT from the level at 0, and that it is the nearest level at or below it |
| **VO7** | **A ceiling that is only in a link,** `includeLinks=true` | *N mm below it* in `linkedMatches`; `needAccessPanel` as with the links left out |
| **VO8** | *Must not be named:* **a floor of this model between a valve and a linked ceiling;** then a linked floor over a ceiling of this model | No ceiling for either |
| | *In the ceiling* - `CHECK_CEILING_COORDINATION`, `tolerance=25` | |
| **VO9** | **Four diffusers:** at 2700, 2400 and 3000, and one 9 m to the side. The first 3D view a perspective one | *AT the ceiling*; *300 mm BELOW*; *300 mm ABOVE*; *NO CEILING above it, nor under it*. The middle two in `outOfPlane`, the last in `noCeilingAbove` |
| **VO10** | **A ceiling that is only in a link,** hidden in every 3D view, `includeLinks=true` | The gap to it in `linkedMatches`, measured in a section |
| | *Sits flat* - `CHECK_SURFACE_FIT`, `direction=0,0,-1`, `maxDistance=3000`, `evenness=5` | |
| **VO11** | **Units on a slab,** the first 3D view cropped with the units outside it, a later one showing them | The later view named, and the units read right |
| **VO12** | *Must not read clean:* **floors hidden in every 3D view** | *does NOT show N of the M*. A unit that met nothing is NOT SURE and in `unsafeToMove` |
| | *What the view hides* - `PLACE_FAMILY_ON_FACE`, `ray=up`; `PROBE_AROUND_ELEMENTS` | |
| **VO13** | **Points under the ceiling,** a 3D view that shows it. Time it in a large model | Placed, hosted on the ceiling |
| **VO14** | *Must be refused:* **the same, ceilings hidden in the view, a roof above** | REFUSED, nothing placed. The ceiling is named with its id and distance |
| **VO15** | *Must be refused:* **a view whose crop leaves the point out** | Nothing placed, *NOT SURE there is no face*, and the crop said |
| **VO16** | *Must be refused:* **a family that is not face-based** | REFUSED, with its placement type |
| **VO17** | **`PROBE_AROUND_ELEMENTS` in a cropped view,** the element outside the crop | *NOT proof that nothing is there*, and that the crop is ON |
| | *On its level* - `PLACE_ACCESSORY_ON_RUN`, `positionAlong=0.5`; read Level and the height back from the valve | |
| **VO18** | **A level pipe of the upper level** | Joined both ends, where version 8 put it. Level is the pipe's, and `onLevel` names it. Then a valve family whose origin planes were moved: its insertion point on the pipe |
| **VO19** | **A riser,** a valve with its ends one above the other; then, *must be refused*, one with its ends side by side | As VO18. Then REFUSED, the riser whole |
| **VO20** | **A sloped pipe** | As VO18 |
| **VO21** | **A pipe of the level at 0 that hangs at 6600** | Level is the one at 0, 6600 above it |
| **VO22** | *Must be refused:* **an upright valve on a level pipe** | REFUSED, the pipe uncut, `onLevel` empty |
| **VO23** | **A schedule of pipe accessories by level** after VO18 | The valve is in it, under its level |
| | *One material* - `SELECT_BY_MATERIAL` | |
| **VO24** | **A name two materials have** | The elements of both, and both ids given |
| **VO25** | **One of those ids** in place of the name | Its elements alone, *id N alone* |
| **VO26** | *Must be refused:* **999999999;** then a part of a name | REFUSED, 20 names at most and the count. Then the names that hold it |
| | *Revit 2020* | |
| **VO27** | **VO1, VO2, VO3, VO9, VO11, VO14, VO18, VO19, VO25 and VO26 on Revit 2020** | As above |

### Run on Revit 2024, 2026-12-28

By the parent session through Heron, on a scratch copy of a sample project of 13,900 elements. What ran of VO1 to VO10 and VO18 to VO25 was at 39cdbee76,
what ran of VO11 to VO17 and VO26 at acdd744ff. **Revit 2020: NOT RUN.** Nothing was signed. The C# behind VO24 and
VO25 moved after they ran: a name that is nowhere is now refused. Only VO26 was run on that.
The C# of `PLACE_ACCESSORY_ON_RUN` moved after VO18 to VO22 too: it reads the insertion point back, not the transform's origin, which stood
852 mm away in a desk of the model. VO18 and VO19 were run again on that, at d95be9c08; VO20 to VO22 were not.

| ID | Result |
|---|---|
| VO1 | **PASS.** 329 for a valve at 3000: the middle of its box is higher than its point |
| VO2 | **PASS** |
| VO3 | **PASS** |
| VO4 | **PASS** |
| VO5 | **24 accessories in 0.9 s.** The 126: NOT RUN |
| VO6 | **PASS** |
| VO7 | NOT RUN |
| VO8 | NOT RUN |
| VO9 | **PASS,** all four. With `includeLinks`, two links read |
| VO10 | NOT RUN |
| VO11 | **PASS.** The first try, at 39cdbee76, FAILED: it took the cropped view as showing everything. Repaired, and it takes the next view |
| VO12 | NOT RUN |
| VO13 | **PASS.** KEPT on the ceiling, 1.9 s with 494 ceilings, floors, roofs and walls |
| VO14 | **PASS.** REFUSED: the ceiling 700 mm off and the face behind it 2546. The first try, at 39cdbee76, FAILED: it was hosted on the roof |
| VO15 | **PASS** |
| VO16 | **PASS** |
| VO17 | **PASS** |
| VO18 | **PASS,** twice. To the millimetre where version 8 put it; version 8 gave no level. At d95be9c08: a pipe at 6000, on the level at 3600, 2400 above it, both ends joined. A family whose origin planes were moved: NOT RUN, the model has no such pipe or duct accessory |
| VO19 | **PASS,** both, twice. At d95be9c08: a riser from 4000 to 7000, the valve 1900 above the level at 3600, so at 5500, the middle. The side-ended one refused, the riser not cut |
| VO20 | **PASS** |
| VO21 | **PASS** |
| VO22 | **PASS** |
| VO23 | NOT RUN |
| VO24 | **PASS** |
| VO25 | **PASS,** each of the two |
| VO26 | **PASS.** Part of a name gave the 5 that hold it |
| VO27 | NOT RUN |
