# Needs checking — Group UX

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-12-28 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group UX - an accessory with side ports stands right or is refused, repaired on 2026-12-28 - PARTLY RUN ON REVIT 2024 (2026-12-28)

**Tracked as GitHub issue [#2491](https://github.com/Ajmalpshaik/Heron-AI/issues/2491) since 2026-12-28** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** a valve with trim ports beside its two pipe ends was judged by the wrong ends, and on a level pipe it cut the pipe and stood
upright with one half open. Seen on Revit 2024 on 2026-12-28 and repaired the same day by a session
with no Revit. What ran since is at the end. **Nothing here is a proof.** The valve part of TU13 in [Group TU](group-tu.md) goes on here.

**Where:** a new scratch model with pipes and ducts that Heron draws; **never a real job model.** Revit 2024 first. Load Revit's own
library family M_Alarm Check Valve, with its 100 and 65 types.

**How the calls are written:** the run selected, then `revit_change` `PLACE_ACCESSORY_ON_RUN` with `positionAlong=0.5` and the
`accessorySymbol` the row names. Read the part back with `REPORT_CONNECTORS`, and Undo between.

| ID | Do this | Pass looks like |
|---|---|---|
| | *Side ports: PLACE_ACCESSORY_ON_RUN version 8* ([row 5b-2630](../fragment-issues/row-5b-2630.md), [row 5b-2631](../fragment-issues/row-5b-2631.md)) | |
| ~~**UX1**~~ | A pipe riser of 100 drawn UP, the 100 valve | KEPT, `placed` 1, both halves joined. `notSized` empty; `notTurned` says only that the run is vertical; one `sidePorts` line, *2 side port(s)*, 50 and 32 |
| ~~**UX2**~~ | A pipe riser of 100 drawn DOWN, the 100 valve | The same as UX1 - no word of 50 as the valve's size |
| ~~**UX3**~~ | A LEVEL pipe of 100, the 100 valve | **Must refuse:** REFUSED, *flow is VERTICAL* in `refusedWhy`, no valve, and the pipe whole under its own id with its length as before |
| ~~**UX4**~~ | A pipe riser of 100, the 65 valve | KEPT and joined. `notSized` opens *THE JOINT SIZES ARE NOT EQUAL* with 100 and 65 for each half. **Write down** if Revit has put a reducer there once the call has ended |
| ~~**UX5**~~ | A level pipe, a Y strainer with two ends | As version 7: turned, sized, joined, `sidePorts` empty |
| ~~**UX6**~~ | A level pipe and, one at a time, an angle valve, a cross or other part with two equal pairs, and a three-way valve | **Must refuse** the first two: REFUSED, with why no run goes through it, the pipe whole. The three-way goes in only if two of its ends are in line, and then its branch is in `sidePorts`. **Write down** if a cross is let in because its family links one pair |
| **UX7** | A level duct and a motorised damper with an electrical connector; then a duct accessory with a small duct port on its side, if one is to hand | KEPT, turned along the duct, sized and joined, no word of a third end. The second names its port in `sidePorts` |
| **UX8** | UX1 and UX3 on Revit 2020 | The same answers |

### Run on Revit 2024, 2026-12-28

By the parent session through Heron, on a new scratch project that was not saved, at 652368446: `PLACE_ACCESSORY_ON_RUN` version 8 and
parts from Revit's own library. Nothing is signed.

| ID | Result | Left |
|---|---|---|
| UX1 | **PASS.** KEPT, `placed` 1, both halves joined, `notSized` empty, `notTurned` says vertical, one `sidePorts` line with 32 and 50. Read back: the two ends 100 and 100, one facing up and one down | - |
| UX2 | **PASS.** The same; no 50 as the valve's size | - |
| UX3 | **PASS.** REFUSED, *its flow is VERTICAL*, `placed` 0; the pipe has the same id and is still 4000 long | - |
| UX4 | **PASS.** Joined, *THE JOINT SIZES ARE NOT EQUAL*, 100 and 65. **Written down:** after the call had ended the ends still read 65, and no reducer was among the 6 elements added | - |
| UX5 | **PASS**, on the pipe UX3 had just refused: KEPT, `sidePorts` and `notSized` empty | - |
| UX6 | **PASS.** M_Multi-Purpose Valve - Angle: REFUSED, *90 degrees apart*. M_Cross - Generic: REFUSED, 2 pairs of its 4 ends and the family links more than one of them. M_3 Way Valve and M_Motor Control Valve - 3 Way, of 100: KEPT, one side port of 100 each. **Written down:** the cross is not let in by its links | - |
| UX7 | **Part, PASS.** M_Control Damper - Automatic - Rectangular on two level ducts of 400x300, one along X and one along Y: turned with the duct, sized, joined, `sidePorts` empty | a damper that has an electrical connector: Revit's library one has none; a duct accessory with a duct port on its side |
| UX8 | NOT RUN | Revit 2020 |
