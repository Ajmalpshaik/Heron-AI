# Needs checking — Group UJ

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-12-27 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group UJ - Create Similar and the two rebar tools of 2026-12-27 - PARTLY RUN ON REVIT 2024 (2026-12-27)

**Tracked as GitHub issue [#2347](https://github.com/Ajmalpshaik/Heron-AI/issues/2347) since 2026-12-27** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** three new tools, written with no Revit. The code compiles on every release each one claims, and
`tests/test_similar_and_rebar_tools.py` runs the sums that need no Revit. **What ran in Revit since is in the results
below the table; nothing here is a proof.**

**Where:** **a new scratch model only, never a real job model.** Revit 2024 first; UJ7 needs Revit 2020. The models each check
stands on are written at the top of the three `tests/cases.yaml`.

| ID | Do this | Pass looks like |
|---|---|---|
| | *CREATE_SIMILAR, new* (#2230) | |
| ~~**UJ1**~~ | **A door, into its own wall and into another.** A door turned to open the other way, with a Comments value. `at=5000,0; 5000,4000`: one place in its wall, one in a second wall. Then the same call again | Two doors of that type, each opening as the first does, the Comments on both, each wall named. The second call makes none. **Must refuse:** a place with no wall, one on top of another door, one 300 mm from the wall's end; and a door with a desk selected together. |
| ~~**UJ2**~~ | **A family on its own, on a face, and in a second place.** A desk turned 30 degrees; a light on a ceiling; a fitting on a wall's face | The desk stands turned and at the same height. The light's Host reads the same ceiling. Write down whether a copy keeps its face; if it does not, the tool must say so and take it back. **Must refuse:** a place past the ceiling's edge; `at=2.4,0; 4.8,0`, metres; a third number. |
| **UJ3** | **A wall and a duct.** A wall with a door in it and its top attached to a roof, `runs=0,9000; 5000,9000`. An insulated, connected duct, `at=` 2 m to the side | One wall with no door in it, and one duct of the same size and offset. It says that the top is not attached, that a door was taken out, that the duct is not connected. The duct's insulation comes along with it. The original's door is still there. |
| | *PLACE_REBAR_BENDING_DETAIL, new, Revit 2024 and later* (#2227) | |
| **UJ4** | **Two bars in a section.** A set of ten stirrups and one L-shaped bar, one bending detail type in the model. Then the L-shaped bar with a point and `rotationDegrees=90`; then the set with `barNumber=5` | Each detail stands to the right of its bar and clear of the other. The one with a point has its middle there. The one for bar 5 is drawn from bar 5: compare it on a set whose bars change in length. **Must refuse:** a second detail for a bar that has one, with no bar named; bar 40 of ten; the beam in place of the bars; a model with no bending detail type, and no type is made. |
| **UJ5** | **Which views Revit takes.** The same bar in a plan, a section, an elevation and a detail view; then a 3D view, a drafting view and a plan that does not show the bar | The first four each get one. **Must refuse:** the last three. If Revit itself refuses one of the first four, write down its words. |
| | *PLACE_FREE_FORM_REBAR, new* (#2228) | |
| **UJ6** | **Bars along drawn lines and typed points.** A structural arc wall and three model arcs in it; then a line and an arc joined, the arc standing up; then two bars of three typed points; then a closed loop, and a spline | One free-form set of 3 bars with each length equal to its arc, on the drawn arcs in a 3D view; the drawn lines stay. Write down whether Revit takes the closed loop and the spline, and whether the bar's middle runs on the line. **Must refuse:** no lines and no points; a wall that is not structural; metres; a bar 20 m away; three lines that meet; a leg too short to bend, and no bar is left. |
| | *Revit 2020* | |
| **UJ7** | **The oldest release.** UJ1's first call, UJ3's wall and UJ6's three arcs. Then ask to *show the rebar bending detail on this view* | The first three as on 2024. **Must refuse:** the last - the bending detail came with Revit 2024, so the tool is not offered and nothing runs. |
| | *What the review changed in Create Similar, 2026-12-27* (#2230) | |
| **UJ8** | **Pinned, swept, insulated, stacked.** A pinned 8 m wall with one wall sweep put on it by hand, `runs=` 5 m long. An insulated duct, `at=` 2 m to the side. A door in a stacked wall, `at=` a place in the same wall, twice. Two doors in a wall whose location line is a face, the new one just clear of the other | The answer says *NOT PINNED, and the original is*, because Revit gives the copy back unpinned; the original is pinned still. It says that one sweep came with it, and nothing of a sweep its type draws. The duct's line says *with insulation that came with it* and *NOT CONNECTED, 2 open connector(s)*. The stacked wall gets one door and the second call makes none. The clear door is made. **Must refuse:** a door that overlaps the other by 100 mm. |

### Run on Revit 2024, 2026-12-27

A scratch project, the three tools as they stood at `20563dc54`. Two of them were repaired after this run, and the first
of them has run since: see below the table. A row not named here has not run.

| ID | Result | Left |
|---|---|---|
| UJ1 | **Part, PASS.** Two doors, one in the original's own wall and one in a second wall, each opening as the first; the second call made none. Refused, or left out with the reason: a place with no wall, one on another door, one too near the wall's end, two elements selected | the Comments value on both |
| UJ2 | **Part, PASS.** The desk turned 30 degrees, twice, both turned the same. A light on a ceiling, copied in the same ceiling. Refused: 2.4 mm apart, as metres; a third number of another height. Left out with the reason: a place past the ceiling's edge | a fitting on a wall's face; the light's Host read apart from the tool's own answer |
| UJ3 | **Part, and the wall FAILED; repaired, and PASSED when run again** (below). An 8 m wall with two doors, copied by `runs` 5 m long and by `at`: each copy kept **both** doors, one of them hanging past the end of the 5 m wall, and the answer said nothing of them. The ids Revit gives back for a copy name the wall and not its doors, so the tool now compares the model before and after the copy, takes out what came with it, looks again, and takes the new one back if anything is left. A connected duct by `at` and by a slanted `runs`, and a pipe: PASS, said *NOT CONNECTED*. An insulated duct: **its insulation came along**, and the answer said *NOT THE SAME: System Type* | an attached top; a wall with several doors made shorter; a curtain wall already standing on the new line; bars or a face fixture on the original |
| UJ4 | **Part, and with no point it FAILED.** With points typed: an L-shaped bar; a second one for it refused; bar 2 of a set; the wall left out; bar 40 of 2 left out; turned 90 degrees with `barNumber=1`, seen in a picture. **With `points` left out it was refused every time**, *"none" has 1 number in it*. **Repaired after the run:** the card said `absent: none` for a list of points. `tests/test_left_out_values.py` now reads every `absent:` in the library | **the first call again, with no points**; stirrups; a set whose bars change in length; a model with no bending detail type |
| UJ5 | **Part, PASS.** A section takes it. Refused: a 3D view, and two plans that do not show the bar | a plan that shows it, an elevation, a detail view, a drafting view |
| UJ6 | **Part, PASS.** Two bars by typed points; an L of three points; one drawn line, which stays; **a closed loop of four sides: Revit takes it.** Refused: no lines and no points, metres, a bar 20 m away, a wall that is not structural, an unknown bar type. A leg too short to bend: Revit refused it, everything was taken back and no bar was left | arcs, a spline, lines that meet |
| UJ7 | **Not run** | all of it |

**Run again after the repair, the same day**, on `70c88d9d2`, Create Similar only. A wall with one door copied: the door was taken out
again and the answer said so, 1 taken out. A duct at a typed place, and a wall along `runs`: made. No place given: refused in words.
**The bending detail with no points was run again later the same day** - UJ4, in the third batch below.

**UJ8 the same day**, on `a6412ea90`, a scratch project on Revit 2024.

| ID | Result | Left |
|---|---|---|
| UJ8 | **Part, PASS.** An 8 m pinned wall with one cornice sweep put on it by hand, `runs` 5 m long: made, *1 wall sweep(s) or reveal(s) came with it*, and that it can be deleted. *NOT PINNED, and the original is*: Revit gives the copy back unpinned. An insulated duct by `at`: *with insulation that came with it*, *NOT CONNECTED, 2 open connector(s)*, System Type not the same. A bare duct: only *NOT CONNECTED*. A sloping duct with `runs`: refused in words, and told to use `at` | a door in a stacked wall; two doors in a wall whose location line is a face |

### Later run on Revit 2024, 2026-12-27 (third batch)

Main `7e257f02e` or `71e31e6d1`, a scratch project, by hand through Heron. No proof: nothing is signed or
promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UJ4 | **Part, PASS**, the run with no points that had not been made again: alone, the detail's middle was level with its bar (1997 against 2000 mm) and to its right; the next one went clear below; a second for the same bar was LEFT OUT | what the row asks beyond this and the earlier run |

### Later run on Revit 2024, 2026-12-28 (eighth batch)

Main `f8e4d65a5`, a scratch model made from one of Autodesk's samples. Nothing is
signed or promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UJ1 | **PASS**, the rest: the Comments value is on the copied doors | - |
| UJ6 | **Part, PASS.** A structural arc wall and three model arcs of radius 5950 at three heights: one free-form set of 3 bars, its box exactly on the arcs, and the lines stay. An arc and a straight line that join: one bar. Three lines that meet: refused, the point named | a spline (no tool draws one in a project); an arc that stands up |

### Later run on Revit 2024, 2026-12-28 (tenth batch)

Main `da5dcaaa2`, scratch models made for the tests. Nothing is signed or
promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UJ1 | **PASS**, complete: one in its own wall and one in another, the Comments copied, none the second time; a door touching one at 900 made, one overlapping by 100 left out naming the door | - |
| UJ3 | **Part, PASS.** The wall: 3 doors taken out, and said. An attached top needs Revit 2025 or later, or a hand | the attached top; a curtain wall already standing on the new line; bars or a face fixture on the original |
| UJ5 | **Part.** A section keeps it, and a 3D view and a drafting view are REFUSED: PASS. Plans, elevations and a detail view that do not show the bar are left out with the reason, and the outcome reads *NOTHING CHANGED* where the row says these must be refused | a plan, an elevation and a detail view that show the bar |
| UJ8 | **Part, PASS.** A pinned wall: *NOT PINNED* said. An insulated duct: *NOT CONNECTED, 2*. Doors in a face-located wall made | a door in a stacked wall |

### Run on Revit 2024, 2026-12-28, thirteenth batch

Scratch models and copies of Revit's own samples. Each row names its commit. Nothing is signed
or promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UJ2 | **Part, PASS** (main `71d1ffeda`): a face-based socket on a wall's face copied 3 m along stands at the same height on the same face; past the wall's end, and off the face, it is LEFT OUT with the reason and the tool to use | the light's Host read apart from the tool's own answer |

### Run on Revit 2024, 2026-12-28, fourteenth batch

Scratch models and copies of Revit's own samples. Each row names its commit. Nothing is signed
or promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UJ2 | **PASS**, complete (commit not named): a ceiling light copied 600 along reads the same ceiling as Host at the same height; past the ceiling's edge it is left out; `at=2.4,0; 4.8,0` REFUSED as metres; a third number REFUSED | - |
