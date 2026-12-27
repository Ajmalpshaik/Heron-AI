# Needs checking — Group UX

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-12-28 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group UX - an accessory with side ports stands right or is refused, repaired on 2026-12-28 - NOT RUN

**Tracked as GitHub issue [#2491](https://github.com/Ajmalpshaik/Heron-AI/issues/2491) since 2026-12-28** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** a valve with trim ports beside its two pipe ends was judged by the wrong ends, and on a level pipe it cut the pipe and stood
upright with one half open. Seen on Revit 2024 on 2026-12-28 and repaired the same day with no Revit. **Nothing here has run, and
nothing here is a proof.** The valve part of TU13 in [Group TU](group-tu.md) goes on here.

**Where:** a new scratch model with pipes and ducts that Heron draws; **never a real job model.** Revit 2024 first. Load Revit's own
library family M_Alarm Check Valve, with its 100 and 65 types.

**How the calls are written:** the run selected, then `revit_change` `PLACE_ACCESSORY_ON_RUN` with `positionAlong=0.5` and the
`accessorySymbol` the row names. Read the part back with `REPORT_CONNECTORS`, and Undo between.

| ID | Do this | Pass looks like |
|---|---|---|
| | *Side ports: PLACE_ACCESSORY_ON_RUN version 8* ([row 5b-2630](../fragment-issues/row-5b-2630.md), [row 5b-2631](../fragment-issues/row-5b-2631.md)) | |
| **UX1** | A pipe riser of 100 drawn UP, the 100 valve | KEPT, `placed` 1, both halves joined. `notSized` empty; `notTurned` says only that the run is vertical; one `sidePorts` line, *2 side port(s)*, 50 and 32 |
| **UX2** | A pipe riser of 100 drawn DOWN, the 100 valve | The same as UX1 - no word of 50 as the valve's size |
| **UX3** | A LEVEL pipe of 100, the 100 valve | **Must refuse:** REFUSED, *flow is VERTICAL* in `refusedWhy`, no valve, and the pipe whole under its own id with its length as before |
| **UX4** | A pipe riser of 100, the 65 valve | KEPT and joined. `notSized` opens *THE JOINT SIZES ARE NOT EQUAL* with 100 and 65 for each half. **Write down** if Revit has put a reducer there once the call has ended |
| **UX5** | A level pipe, a Y strainer with two ends | As version 7: turned, sized, joined, `sidePorts` empty |
| **UX6** | A level pipe and, one at a time, an angle valve, a cross or other part with two equal pairs, and a three-way valve | **Must refuse** the first two: REFUSED, with why no run goes through it, the pipe whole. The three-way goes in only if two of its ends are in line, and then its branch is in `sidePorts`. **Write down** if a cross is let in because its family links one pair |
| **UX7** | A level duct and a motorised damper with an electrical connector; then a duct accessory with a small duct port on its side, if one is to hand | KEPT, turned along the duct, sized and joined, no word of a third end. The second names its port in `sidePorts` |
| **UX8** | UX1 and UX3 on Revit 2020 | The same answers |
