# Needs checking — Group UT

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-12-28 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group UT - moves, turns and refusals that are read back and say why, repaired on 2026-12-28 - PARTLY RUN ON REVIT 2024 (2026-12-28)

**Tracked as GitHub issue [#2456](https://github.com/Ajmalpshaik/Heron-AI/issues/2456) since 2026-12-28** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** each tool below counted a change on the call alone, or refused an element and gave no reason or the wrong one. Repaired
by a session with no Revit. What ran since is at the end. **Nothing here is a proof.**

**What was checked without Revit:** the cards compile for every Revit release they claim, and the smaller ones ran whole against a
stand-in model in the suites the rows name.

**Where:** a new scratch model or a copy of one of Revit's own samples, **never a real job model**. Revit 2024 first. **Pin one
element of each set before the call:** Revit takes a pinned one's move and refuses the whole job at the end, so Heron must not try it.

**How the calls are written:** each line of `values` is one `name=value`. `[ ]` is what to fill in from the model.

| ID | Do this | Pass looks like |
|---|---|---|
| ~~**UT1**~~ | **Two settings, the second refused by Revit** ([row 5b-2530](../fragment-issues/row-5b-2530.md)). `revit_change` `SET_ENERGY_SETTINGS`, `settings=sliver space tolerance=310; core offset=99999999`; then the first alone. `SET_MECHANICAL_SETTINGS`, `settings=air density=1.3; duct fitting annotation size=99999999`; then the first alone | **Must refuse** both pairs: REFUSED, and Revit's own window still shows the old values. Each single one is KEPT |
| ~~**UT2**~~ | **A desk that stays on its level** ([row 5b-2448](../fragment-issues/row-5b-2448.md)). `PLACE_FAMILY_INSTANCES`, a desk 900 mm above its level, then on it | **Must refuse** the first and say *its Elevation from Level is read-only - this family stays on its level*. The second is placed |
| ~~**UT3**~~ | **A size the standard has not got** ([row 5b-2449](../fragment-issues/row-5b-2449.md)). `CREATE_MEP_RUNS`: a conduit at 40 and at 41 mm; a pipe at 33 and at 50 mm; a cable tray 310 mm wide | **Must refuse** 40 and 33, with the nearest sizes named and nothing drawn. The others are drawn; the tray, which Revit keeps at any width, is drawn and its reply says that 310 is not in the project's list |
| ~~**UT4**~~ | **Runs moved aside and things lined up** ([row 5b-2459](../fragment-issues/row-5b-2459.md)). `OFFSET_ELEMENTS` on two pipes, one pinned, then on the pinned one alone. `ALIGN_ELEMENTS` with a reference from the selection: two free desks and a pinned one along X; then a desk to a reference that stands higher, `alignZ` | The free ones stand on the line, and the pinned one is named and has not moved. **Must refuse** the pinned one alone, and the desk upwards: *its Elevation from Level is read-only* |
| ~~**UT5**~~ | **Notes and tags** (row 5b-2459). `MOVE_ANNOTATION` on a text note, then on a pinned one; `ARRANGE_TAGS` on a plan full of duct tags | The note stands at the point. **Must refuse** the pinned one, *it was not tried*. The count of tags moved is Revit's own count |
| ~~**UT6**~~ | **Flips, and a colour legend that is there already** (row 5b-2459). `FLIP_ELEMENTS` on a door, then on a desk; `APPLY_COLOR_FILL_SCHEME` twice in one view, the second time with another legend point | The door is flipped. **Must refuse** the desk, which has no flip control. The second call says the legend *was moved to the point* |
| **UT7** | **Whole pieces of a run** (row 5b-2459). `PLACE_FLOW_ARROWS` on a plan, an elevation, a section and a view with its crop turned; `OFFSET_MEP_SECTION` on a pipe up and a duct down, then with a stretch past the end; `COPY_ELEMENTS` round a point: a desk, a wall, two ducts joined by an elbow | Each arrow points the way the air goes, and none is taken off as *another way* that was right. The raised stretch stands where asked and the far joints have not moved. **Must refuse** the stretch past the end. Each copy stands on the ring |
| **UT8** | **An element left out says why** ([issue #2424](https://github.com/Ajmalpshaik/Heron-AI/issues/2424), row 5b-2509). One pinned among three, then the pinned one alone: `CENTER_ROOM_TAGS`, `ROTATE_ELEMENTS`, `MIRROR_ELEMENTS`. `FORCE_TAG_LEADER_LSHAPE` on three duct tags, one pinned. `SET_CATEGORY_VISIBILITY` in a view whose template holds the setting, then in one with none. `RENUMBER_SEQUENTIAL` on three doors with a parameter they have not got, then with *Mark* | The others are done, and the reply gives the reason for each one left out. **Must refuse** the pinned one alone, the view with the template, by the template's name, and the parameter that is not there |
| **UT9** | **What was hidden in a copied view** ([row 5b-2532](../fragment-issues/row-5b-2532.md)). `TRANSFER_VIEWS_BETWEEN_DOCUMENTS`: a drafting view with three lines, one hidden with *Hide in View*; a legend with one hidden line; a drafting view that holds a reference section. `INSERT_VIEWS_FROM_FILE`: the first of them from its file; then a name the file has not got | What shows is here once, and the reply counts what was hidden and stayed behind. The mark is named by the view it points at. **Must refuse** the last, with the drafting views and legends the file has |
| **UT10** | **Revit 2020.** UT1, UT2, UT3, UT4 and UT9 again, one call that works and one that is refused each | As on Revit 2024 |
| ~~**UT11**~~ | **A family with nothing labelled** ([row 5b-2533](../fragment-issues/row-5b-2533.md)). A scratch family with a revolve whose End Angle is linked to a parameter, and no labelled dimension: `FLEX_FAMILY`, `trials=[the parameter]=100`. Then a family with one labelled dimension, one trial | The first ends with *NO SIZE COULD BE COMPARED* and `allHeld` false. *NOT EVERYTHING HELD* is not there. The second ends as before: *Every labelled dimension ...*. **Must refuse** a parameter that is not there |
| **UT12** | **UT1 on two more settings tools** (row 5b-2530). `SET_STRUCTURAL_SETTINGS`, `settings=beam/truss cutback=50; column cutback=99999999`; then the first alone. `SET_REINFORCEMENT_SETTINGS` in a model that holds rebar, `settings=rebar presentation in view=first and last; include hooks in rebar shape definition=[the opposite of what it is]`; then the first alone. If Revit takes the second value, try another it does not take, and write down which | **Must refuse** both pairs: REFUSED, never KEPT, and Revit's own window still shows the old values. Each single one is KEPT |
| ~~**UT13**~~ | **Walls that meet at the corners** ([row 5b-2534](../fragment-issues/row-5b-2534.md)). `COPY_ELEMENTS`, `offset=0,0,0`, `count=4`, `sweepDegrees=360`, `turnCentreMm=[the centre]`: a wall 6000 mm long, its line 3000 mm from the centre; the same 3500 mm from it. Count 2; six walls that run into the centre; five that cross there; a ring of desks. Then a wall onto two levels, `turnDegrees=90` about its corner | The first is a closed square of four joined walls, 6000 mm on a side, and the original has not moved. The others are as before. Each level's copy is turned 90 degrees more than the one below. **Must refuse** `sweepDegrees=720` |

### Run on Revit 2024, 2026-12-28

By the parent session through Heron, on scratch models. A check not named here has not run.

| ID | Result | Left |
|---|---|---|
| UT1 | **PASS,** four calls. *core offset must be between 0 and 30000 feet. NOTHING WAS CHANGED - the 1 setting(s) already written were put back*, and REFUSED; the same for the duct fitting annotation size. Revit reported no change event for either. Each single setting: KEPT, 1 changed | |
| UT2 | **PASS.** *0 mm above the level where 900 mm above it was asked, and its Elevation from Level is read-only - this family stays on its level*; on the level it is placed | |
| UT3 | **PASS,** four calls. 40 mm: *its nearest are 35 and 41 mm*; 41 drawn. A pipe at 33: nearest 32 and 40; 50 drawn. The tray at 310 is kept and its sentence is there | |
| UT4 | **PASS.** One of two pipes offset, the pinned one named and in place; alone, REFUSED. Two desks in line, the pinned one *1100 mm off the line: it is pinned*. The desk upwards: REFUSED, 0 aligned, not moved | |
| UT5 | **PASS.** The note moved, the pinned one REFUSED and not tried. 151 duct tags: 92 moved by the reply and by Revit's own count, none refused | |
| UT6 | **PASS.** A door flipped; the desk REFUSED, *its family has no flip control for the hand*. The legend: made, then *it was moved to the point*, read there | |
| UT7 | **Part, PASS.** Arrows: 12 on a plan and 48 on an elevation, as the version before, none taken off wrongly. A pipe up 400 mm at 90 degrees and a duct down 300 at 45, five pieces each, the far joints in place; past the end refused. Copies round a point: a desk 7, a wall 3, two ducts with their elbow 8 pieces | the arrows in a section and in a view with its crop turned |
| UT8 | **PASS,** but for what is left. Room tags: two centred on their rooms' points, the pinned one *unpin it first*; alone REFUSED. Desks: two turned and two mirrored, the pinned one named with the reason; alone REFUSED; as copies all three. **Revit bends a pinned tag's leader,** so none was refused; on the 151 tags of the HVAC sample 8 bent, 31 already straight, 112 with no leader. The view with a template: REFUSED, by the template's name; without one, switched. Doors: *it has no parameter called ...*, REFUSED; with *Mark* two numbered. A duct turned with no pivot gave the reason under NOTHING CHANGED; repaired, and at `2e0e0bc4d` REFUSED, with its id in `refused` | a tag on a room of a link that is not loaded |
| UT9 | **Part, PASS.** The drafting view here once, *2 of 2*, and *1 element(s) hidden in ... were NOT copied*; the same from its saved file. A name the file has not got: REFUSED with ten of its twelve views named. **A legend's hidden note comes along, and is hidden here too** (28 of 28 read back), so nothing is said of it. A line that only said *1 x Element with no category* was taken out after this run | the mark of a reference section |
| UT11 | **PASS,** both. The revolve at 100: `allHeld` false, no *NOT HELD* anywhere, and *NO SIZE COULD BE COMPARED - this family has no labelled dimension and no tied connector to read*. A family with labelled sizes at 507: `allHeld` true, 3 of 3 driven sizes, the old last line | |
| UT12 | **Reinforcement: PASS,** in a model with 7 bars. The pair: REFUSED with Revit's words, *Cannot change the RebarShapeDefinesHooks property ... because the document contains one or more Rebar elements. NOTHING WAS CHANGED - the 1 setting(s) already written were put back*, and the presentation still reads *show all*. The first alone: KEPT and read back. **Structural: the good half PASS** - KEPT and read back, the same again NOTHING CHANGED, a setting named twice REFUSED before anything is written. **Its refusal was not caused:** no value was found that Revit refuses. It took a column cutback of 99999999 and of -5, a parallel line offset of 99999999, a symbol spacing of -10 and of 0, and a brace cutback of 1e30 | a structural setting that Revit refuses, if one is ever found |
| UT13 | **PASS** at `045cc77ed`. The square: four walls, each 6000 long, all four corners closed, the original not moved. The same with a door in each wall: four doors, each in its own wall. 3500 mm from the centre nothing touches. Count 2, six walls into the centre, five that cross there, a ring of eight desks and four ducts: right. Onto one other level, turned 90 degrees where a wall already stood, and with no turn: right, one storey above | `sweepDegrees=720`, and two levels in one call |

The first run found that `ALIGN_ELEMENTS`, `FLIP_ELEMENTS` and `MOVE_ANNOTATION` ended as NOTHING CHANGED where nothing at all could be
done. That was repaired, and the results above are of the repaired versions.

Nothing here signs or promotes anything.

### Run on Revit 2024, 2026-12-28, thirteenth batch

Scratch models and copies of Revit's own samples. Each row names its commit. Nothing is signed
or promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UT13 | **PASS**, the last two parts (at `045cc77ed`, the FIX7 branch): `sweepDegrees=720` REFUSED, *goes round more than once ... 360 is a full circle. Nothing was copied*; a wall onto two levels with `turnDegrees=90` about its corner: the copies are turned 90 and 180 degrees, 3600 and 7200 mm above, the original not moved | - |

### Run on Revit 2024, 2026-12-28, fourteenth batch

Scratch models and copies of Revit's own samples. Each row names its commit. Nothing is signed
or promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UT7 | **Part, PASS** (commit not named): in a plan whose crop is turned 35, 6 arrows, all along the runs towards the diffusers, the picture looked at; a section that cuts across the duct places 0, *go straight towards or away from the reader in this view* | the arrows in a section lying along a duct |
| UT8 | **Part, PASS** (main `48cc636e0`): `ROTATE_ELEMENTS`, `MIRROR_ELEMENTS` and `CENTER_ROOM_TAGS` with one pinned: the others done and the reason given; the pinned one alone REFUSED; a category a view template holds REFUSED by the template's name, with none KEPT; a parameter that is not there REFUSED, each named, and *Mark* KEPT | `FORCE_TAG_LEADER_LSHAPE` with a pinned tag; a tag on a room of a link that is not loaded |
