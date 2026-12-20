# Needs checking — Group TM

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group TM - RESHAPE_FLEX version 1 reshapes a flex duct or flex pipe in place, ends kept joined, with a smooth "make it flow" shape - BUILT, NOT RUN IN REVIT (2026-12-20)

**Why:** Ajmal PS on the QPDC model, Revit 2024 (2026-12-20), connecting FCU supply branches to linear slot diffuser
collars. Flexes drawn tight - 2 or 4 points over a 237 mm across x 164 mm down offset at d200 - showed almost nothing
in 3D, and CREATE_MEP_RUNS can only DRAW a flex: the one fix was delete, save, redraw, with both joints dropped in
between. [`reshape-flex`](../../brain/fragments/reshape-flex/fragment.yaml) sets `FlexDuct.Points` /
`FlexPipe.Points` on the flex that is there, ends unchanged, and its tangents. Compiles on 2020-2027.

**Where:** Revit 2024, session 5652 (never 15588 = QPDC). **A scratch copy only**, under
`%TEMP%\heron-work\flex-vertices`, never a working model: a d200 duct end and a d200 diffuser neck 237 mm across and
164 mm down from it, joined by a tight 4-point flex duct; a flex whose two ends face each other in line; a flex
joined at one end only. Every run rolled back unless said. Check `revit_health` for a running job first - the
session is shared.

| ID | Do this | Pass looks like |
|---|---|---|
| **TM0** | **The premise.** View image of the tight 4-point flex BEFORE any reshape | The flex body barely shows - if it shows fine, the cause is not the points and the smooth shape needs rethinking |
| **TM1** | The tight flex selected, points left out | reshaped 1; shapes: smooth, leads cut to a third, 9-11 points; both ends "still joined", gap 0 mm, at their old points; a view image shows the flex body |
| **TM2** | The in-line flex, points left out | "straight - ... two points"; both ends still joined, gap 0 |
| **TM3** | The flex joined at one end only, points left out | joined end still joined, gap 0; free end "not joined (it was not before)", not moved |
| **TM4** | The tight flex, `points=` two interior points | 4 points now; both ends joined |
| **TM5** | **Negative:** a rigid duct selected | refused, notReshaped names it, nothing changed |
| **TM6** | **Negative:** the tight flex, `maxLengthMm=100` | throws, nothing kept, the flex exactly as it was |
| **TM7** | A flex PIPE, points left out | as TM1 |
| **TM9** | **Room warning.** The QPDC field layout: d200, branch end facing +Y, neck facing -Y 164 mm lower, 237 mm apart in Y - then the same at 347 mm | 237: a *NOT ENOUGH ROOM* finding (under 300 mm = 1.5 x d200). 347: none, and the flex shows in a view image. Field result 2026-12-20: at 237 the 2-, 4- and 6-point flexes all drew badly; at 347 a 2-point flex drew fine |
| **TM8** | **Revit 2020** (D-131) | TM1 to TM6 answer the same |
