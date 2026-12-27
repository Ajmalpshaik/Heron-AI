# Needs checking — Group UJ

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-12-27 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group UJ - Create Similar and the two rebar tools of 2026-12-27 - NOT RUN

**Tracked as GitHub issue [#2347](https://github.com/Ajmalpshaik/Heron-AI/issues/2347) since 2026-12-27** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** three new tools, written with no Revit. The code compiles on every release each one claims, and
`tests/test_similar_and_rebar_tools.py` runs the sums that need no Revit. **Nothing here has run in a model, and nothing here
is a proof.**

**Where:** **a new scratch model only, never a real job model.** Revit 2024 first; UJ7 needs Revit 2020. The models each check
stands on are written at the top of the three `tests/cases.yaml`.

| ID | Do this | Pass looks like |
|---|---|---|
| | *CREATE_SIMILAR, new* (#2230) | |
| **UJ1** | **A door, into its own wall and into another.** A door turned to open the other way, with a Comments value. `at=5000,0; 5000,4000`: one place in its wall, one in a second wall. Then the same call again | Two doors of that type, each opening as the first does, the Comments on both, each wall named. The second call makes none. **Must refuse:** a place with no wall, one on top of another door, one 300 mm from the wall's end; and a door with a desk selected together. |
| **UJ2** | **A family on its own, on a face, and in a second place.** A desk turned 30 degrees; a light on a ceiling; a fitting on a wall's face | The desk stands turned and at the same height. The light's Host reads the same ceiling. Write down whether a copy keeps its face; if it does not, the tool must say so and take it back. **Must refuse:** a place past the ceiling's edge; `at=2.4,0; 4.8,0`, metres; a third number. |
| **UJ3** | **A wall and a duct.** A wall with a door in it and its top attached to a roof, `runs=0,9000; 5000,9000`. An insulated, connected duct, `at=` 2 m to the side | One wall with no door in it, and one duct of the same size and offset. It says that the top is not attached, that a door was taken out, that the duct is not connected and has no insulation. The original's door is still there. |
| | *PLACE_REBAR_BENDING_DETAIL, new, Revit 2024 and later* (#2227) | |
| **UJ4** | **Two bars in a section.** A set of ten stirrups and one L-shaped bar, one bending detail type in the model. Then the L-shaped bar with a point and `rotationDegrees=90`; then the set with `barNumber=5` | Each detail stands to the right of its bar and clear of the other. The one with a point has its middle there. The one for bar 5 is drawn from bar 5: compare it on a set whose bars change in length. **Must refuse:** a second detail for a bar that has one, with no bar named; bar 40 of ten; the beam in place of the bars; a model with no bending detail type, and no type is made. |
| **UJ5** | **Which views Revit takes.** The same bar in a plan, a section, an elevation and a detail view; then a 3D view, a drafting view and a plan that does not show the bar | The first four each get one. **Must refuse:** the last three. If Revit itself refuses one of the first four, write down its words. |
| | *PLACE_FREE_FORM_REBAR, new* (#2228) | |
| **UJ6** | **Bars along drawn lines and typed points.** A structural arc wall and three model arcs in it; then a line and an arc joined, the arc standing up; then two bars of three typed points; then a closed loop, and a spline | One free-form set of 3 bars with each length equal to its arc, on the drawn arcs in a 3D view; the drawn lines stay. Write down whether Revit takes the closed loop and the spline, and whether the bar's middle runs on the line. **Must refuse:** no lines and no points; a wall that is not structural; metres; a bar 20 m away; three lines that meet; a leg too short to bend, and no bar is left. |
| | *Revit 2020* | |
| **UJ7** | **The oldest release.** UJ1's first call, UJ3's wall and UJ6's three arcs. Then ask to *show the rebar bending detail on this view* | The first three as on 2024. **Must refuse:** the last - the bending detail came with Revit 2024, so the tool is not offered and nothing runs. |
