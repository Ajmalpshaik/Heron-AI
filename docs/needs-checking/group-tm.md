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

### Run 2026-12-20, Revit 2024 (session 5652) - on a scratch copy only

`%TEMP%\heron-work\flex-vertices\Flex Vertices Test.rvt` (disk copy of the flex-rect scratch, never QPDC).
Set up with CREATE_MEP_RUNS (kept in the scratch only): seven d200 "Round Duct: Taps / Short Radius" stubs on
Supply Air, Level 1, and four "Flex - Round" flexes joined to them (7 joints, gap 0): A 976173 - ends 237 mm apart
in Y, 164 mm drop, end facing +Y / -Y (the QPDC layout), 4 points; B 976176 - the same at 347 mm; C 976179 - ends
in line facing each other 500 mm apart, kinked 4 points; D 976182 - joined at its first end only. RESHAPE_FLEX was
run from this branch with `heron_bridge_client.py fragment reshape-flex --write` (rolled back), the flex handed on
from FILTER_ELEMENTS_BY_ID by `--expect-from`.

- **TM0 PASS** - view image of A before: almost no flex body between the stubs; B at 347 mm shows a body.
- **TM1 + TM9 (237) PASS**, rolled back - A: smooth, leads 96.1 mm ("asked 200, cut to a third of the 288.2 mm
  between the ends"), 4 points -> 11, length 328.8 -> 387.1 mm; first end still joined to 976138 gap 0 mm faces
  (0,-1,0) lines up; last end still joined to 976141 gap 0 mm faces (0,1,0) lines up; NOT ENOUGH ROOM given
  ("only 237 mm ... under 1.5 x its 200 mm size (300 mm)").
- **TM9 (347) PASS**, rolled back - B: leads 127.9 mm, 4 -> 11 points, 405.8 -> 464.5 mm, both ends still joined
  (976144 / 976147) gap 0 mm, lines up, and NO room warning.
- **TM2 PASS**, rolled back - C: "straight - the two ends face each other, so two points", 4 -> 2 points,
  554.6 -> 500 mm, both ends still joined gap 0 mm.
- **TM3 PASS**, rolled back - D: joined end still joined to 976156 gap 0 mm; free end at 56000,900,2700 "not
  joined (it was not before)", not moved, faces (0,0.614,-0.789), lines up.
- **TM4 PASS**, rolled back - A with `points=50000,600,3000; 50000,640,2836`: "through the 2 point(s) given",
  4 points, both ends still joined gap 0 mm; NOT ENOUGH ROOM given again.
- **TM5 PASS** - rigid duct 976138: refused "no flex duct or flex pipe was handed in", notReshaped names it.
- **TM6 PASS** - A with `maxLengthMm=100`: threw "the new shape measures at least 385.3 mm, over the 100 mm
  limit given", NOTHING kept.
- **Extra negative PASS** - A and B with `points=` one point: refused "points were given and 2 flexes were
  handed in".
- **KEPT once** (`--write --apply`, scratch saved first as D-246 asks) on A and B: the same report as the
  rolled-back runs - both flexes 11 points, all four ends still joined, gap 0 mm.
- **3D PICTURE AFTER THE KEPT RESHAPE - NOT BETTER (an honest negative).** View images of A and B after the
  11-point smooth shape: both flex bodies still squashed between the stubs; B (347 mm) looks no better than its
  old 4-point shape, if anything flatter. The joints held, but at these short lengths the smooth S does NOT
  make the flex show - consistent with the field result (room, not points). The NOT ENOUGH ROOM warning is the
  useful part for this case; whether the smooth shape helps a LONGER flex is not tested. OWED: decide whether
  smooth mode should add points at all under some length (owner's call).
- **NOT RUN:** TM7 flex pipe, TM8
  Revit 2020. Still owed: whether the reshaped 237 mm flex draws any better in 3D - the field result says room,
  not points, is the cure, so the warning is the main help there.

### Version 2 (2026-12-20, Ajmal PS "Yes, change it") - re-run on the same scratch copy, rolled back

A tight offset (ends facing the same way, under 1.5 x size straight between them) now stays TWO points in the
smooth shape. Compiles 2020-2027.

- **A (237 mm) PASS** - "two points, ends aimed - too tight for a smooth S", 11 points (kept earlier) -> 2,
  387.1 -> 297.7 mm, both ends still joined gap 0 mm, lines up, NOT ENOUGH ROOM given.
- **B (347 mm) PASS** - above the 300 mm line, still the smooth S (11 points), both ends joined gap 0 mm.
- **D (500 mm, one end free) PASS** - smooth S as in version 1, joined end gap 0, free end not moved.
- **NOT CHECKED:** a 3D picture of the 2-point A (the field result already says 237 mm draws badly at any point
  count), and whether 347 mm would draw better as 2 points than as the S - the version 1 pictures hint so, which
  would mean the 1.5 x line is too low for this rule. Owner's call after a look in QPDC.
