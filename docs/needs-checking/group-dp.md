# Needs checking — Group DP

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-10-12 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group DP - modelling: walls attached, faces painted, mass floors, wall sweeps, fascias, gutters and slab edges, reference plane lengths, radial grids (2026-10-12)

**Tracked as GitHub issue [#993](https://github.com/Ajmalpshaik/Heron-AI/issues/993) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

The sixth batch of the gap fill (`work-notes/plans/gap-fill-2026-10-12.md` *(retired 2026-12-04, row 5b-2146 - its rules in the `heron-fragment-author` agent, its limits in [52](../52-revit-ribbon-coverage.md#the-api-cannot-do-it-or-needs-another-api))*).

**What was built - seven new capabilities.** `ATTACH_WALLS` (FRG-ELE-081, Revit 2025 on - the release that
opened wall attachment to code). `PAINT_FACES` (082): all, vertical, top, bottom, a wall's sides, or its
reveals. `CREATE_MASS_FLOORS` (083). `PLACE_WALL_SWEEPS` (084). `CREATE_EDGE_SWEEPS` (085): fascia and gutter
on roof eaves, slab edge round a floor, the edges taken from the host. `SET_REFERENCE_PLANE_LENGTH` (086).
`CREATE_RADIAL_GRIDS` (FRG-GEO-063) - `CREATE_GRIDS` is PROVEN and straight only.

**Not built, and recorded in the plan:** a floor boundary replaced in place (needs sketch-edit mode, which
cannot start inside an open change); a wall's location line and slanted walls are parameters
`WRITE_ELEMENT_PARAMETERS` already writes by Revit's own words, owed its proof on them.

**What the code assumes and only Revit can say:** that the reveal faces are found as the code reasons (upright
faces square to the wall that are not its ends, and level faces that are not its top or bottom); that an eave
is the lowest level edge of a roof's upward face; that a wall sweep's `Distance` is from the wall's base.

**Measured without Revit, 2026-10-12.** Every Revit API member was read off `RevitAPI.xml` in the Nice3point
reference packages for all eight releases. Each fragment compiles on every release it declares
(`tools/check-fragments-compile.py`, all eight run), passes the author gate, and the job file reads `7 WOULD RUN`
under `batch-prove --dry-run`. **Nothing below has run in Revit.**

Never on a working project. With `HERON_CLIENT_ID=heron-pc`, `--session <process id>` when two Revits are
connected, and `< /dev/null` on every line.

| # | Run | Look for |
|---|---|---|
| **DP1** | Arrange on **Revit 2025**: the scratch project the header of [`gap-fill-modelling-2026-10-12.yaml`](../../tools/jobs/gap-fill-modelling-2026-10-12.yaml) describes | the Level 1 room under the hip roof, the two Level 2 walls, the floor, the mass, the three reference planes |
| **DP2** | `python tools/batch-prove.py tools/jobs/dp-ready-revit2025-2026-12-09.yaml --release 2025 --session <pid>` (the 2026-10-12 file is replaced - it names retired cards), the title filled | each positive answers and each negative is empty or refused as the job's notes say. Look at the model afterwards - nothing left: rollback has failed on this PC before (BD1) |
| **DP3** | paint-faces reveals by hand, kept, in a Realistic 3D view | the window's jambs, head and sill and the door's jambs and head painted; the wall faces and ends not |
| **DP4** | create-edge-sweeps fascia on the hip roof, kept | a fascia along the four eaves, joined at the corners |
| **DP5** | place-wall-sweeps skirting, kept | the skirting runs each wall and stops at the door |
| **DP6** | `WRITE_ELEMENT_PARAMETERS` on a wall: Location Line = Core Centerline, then Cross-Section = Slanted with Angle From Vertical 5 | both read back in Properties - the two jobs the plan says need no new card |
| **DP7** | The rest on **Revit 2020** and **2027** (attach-walls on 2027 only) | the same answers. Compiled on every declared release; what Revit DOES was measured on none |
| ~~**DP8**~~ | The signatures, on the owner's word only, after the rows above | `python brain/heron_validate.py accept <fragment> --by "Ajmal PS"` for each of the seven **PASSED - matched 2026-12-03 (R3, a cloud session, no Revit) to the result already recorded; nothing was run again.** All seven cards this row names were signed: `attach-walls` (2026-11-07), `paint-faces`, `create-mass-floors`, `place-wall-sweeps`, `create-edge-sweeps` and `set-reference-plane-length` (2026-10-18, PROVEN, none moved since), and `create-radial-grids` (signed 2026-10-19, then merged into `create-grids` on 2026-11-01). |

### Run on Revit 2024, 2026-12-27 (evening)

Cards from main `dba1e2284`, on a scratch project, changes kept in it. Run by the session that had Revit open and
written up by one that had none, from its replies. **No run here is a proof: nothing is signed or promoted.** A row
not named here did not run.

| ID | Result | Left |
|---|---|---|
| DP5 | **Part.** `place-wall-sweeps` v1: one wall, type *Cornice*, interior, at 0 mm - 1 made and read back on its wall, kept. A type name nothing has made nothing and listed the types, but read NOTHING CHANGED (row [5b-2407](../fragment-issues/row-5b-2407.md)'s issue carries it) | the four walls, a skirting type, the look at the door |
| DP6 | **Part.** `write-element-parameters` v11: Location Line = Core Centerline kept | the look in Properties; the Cross-Section half, which another session is repairing and is not written here |

### Ready to run (2026-12-09)

*Written in a cloud session with no Revit (J11, issue #993). Nothing here has been run; no result is claimed.*
All seven cards are PROVEN (six on Revit 2020, `attach-walls` on 2026, `create-grids` version 5 - which took
`create-radial-grids` in - on 2020), so DP2 and DP7 are release proofs (D-131) and DP3 to DP6 are looks in
Revit. Ask to Keep **on** for DP3 to DP6, on a scratch copy only.

| # | Do | Look at | PASS | FAIL |
|---|---|---|---|---|
| DP1 | Make *Heron Gap Fill Modelling Test* as the header of [`dp-ready-revit2025-2026-12-09.yaml`](../../tools/jobs/dp-ready-revit2025-2026-12-09.yaml) says, on Revit 2025; save it | the model | the room under the hip roof, two Level 2 walls, the floor, the mass over four levels, three reference planes | - |
| DP2 | `python tools/batch-prove.py tools/jobs/dp-ready-revit2025-2026-12-09.yaml --release 2025 --session <pid>`, then `python brain/heron_validate.py review <fragment>@2025` for each | the report; the model afterwards | 7 `PASS`; nothing left in the model | any other verdict - read its line; anything left (rollback - BD1) |
| DP3 | Select the four Level 1 walls: *"Paint the reveals of the selected walls with Glass."* - **Keep**; open a 3D view, Visual Style Realistic | the window and door openings | the window's jambs, head and sill and the door's jambs and head painted; wall faces and ends not | a wall face or end painted, or an opening face missed |
| DP4 | Select the hip roof: *"Add a fascia along the eaves of this roof."* - **Keep** | 3D view at each corner | one fascia along the four eaves, joined at the corners | a gap or overlap at a corner, or a fascia on a ridge or hip |
| DP5 | Select the four Level 1 walls: *"Place a skirting wall sweep on the inside of these walls at the base."* - **Keep** | plan and 3D at the door | the skirting runs each wall and stops at the door | it runs across the door opening |
| DP6 | Select one wall: *"Set this wall's Location Line to Core Centerline."* - **Keep**; then *"Set its Cross-Section to Slanted with Angle From Vertical 5."* - **Keep** | Properties | Location Line *Core Centerline*; Cross-Section *Slanted*, Angle From Vertical 5 deg | either value not read back, or a refusal naming the parameter |
| DP7 | Revit 2027, the same model: `... --release 2027 --session <pid>` (same file); then `review <fragment>@2027`. On Revit 2020 every card but `attach-walls` is proved already and `attach-walls` is 2025 on - nothing to run | the report | the same answers as DP2 | any difference - record it |

**`ATTACH_WALLS` run on 2026-11-07, Revit 2026, for issue #799 item 2** (session 35148, every run rolled back), on a scratch project `Attach Walls Scratch 2026` (Revit 2026's DefaultMetric template, made and opened by Heron, saved under the owner's Desktop\Heron Test): four Generic - 200mm walls, 3000 mm high on Level 1, in a 10 x 8 m rectangle, under a flat Basic Roof: Generic - 400mm at Level 2 (4000 mm); two more walls 20 m away with nothing over them. Each set picked with SELECT_IN_REGION. **Positive** (the four, where top): `attached 4`, *"wall 354975: top attached to Roofs 354983"* and the same for 354976 to 354978, *"4 wall(s) attached at the top and read back"*. **Negative** (the two): `attached 0`, `noTarget 2 item(s) [354979, 354980]`, *"Nothing to attach to above"*. The draft waits for the owner's signature. Not run here: a base attached to a floor below or a toposolid (DR8), and `detach`.

### Run on Revit 2024, 2026-12-27

Cards from main `dba1e2284`, on a new scratch model that was not saved as proof of anything; not workshared. Run by the session that had Revit open and
reported to the one that wrote this page, which had none. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| DP3 | **Part.** 5 door reveals painted and counted | looked at in a 3D view; a window |
| DP4 | **Part.** A fascia made | the corners looked at, on a hip roof |

Nothing here signs or promotes anything.
