# Needs checking — Group DK

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-10-12 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group DK - walls, grids, lines and reference planes a fraction of a degree off an axis turned onto it (2026-10-12)

**Tracked as GitHub issue [#993](https://github.com/Ajmalpshaik/Heron-AI/issues/993) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Reconciled against main 2026-12-03 (R3, a cloud session, no Revit; nothing was run).** Since this group was written: `straighten-off-axis-lines` is PROVEN at version 1 (last proof 2026-10-18, Project1, Revit 2020); `rotate-elements` is PROVEN at version 4 (last proof 2026-11-16, Heron OB Test, Revit 2024); it was version 1 when this was written; `select-with-warnings` was retired (DEPRECATED, merged into `read-model-warnings`). DK8 is struck: the card is signed. DK3 named a retired card and is re-run with the live one.

The second batch of the gap fill (`work-notes/plans/gap-fill-2026-10-12.md` *(retired 2026-12-04, row 5b-2146 - its rules in the `heron-fragment-author` agent, its limits in [52](../52-revit-ribbon-coverage.md#the-api-cannot-do-it-or-needs-another-api))*).
Revit's "slightly off axis" warning comes on walls, grids, lines, reference planes, room separation, area
boundary and sketch lines. Here it is one job, because it is: a straight line a fraction of a degree off an
axis, turned about one end until it lies on it.

**What was built - one new capability.** `STRAIGHTEN_OFF_AXIS_LINES` (FRG-ELE-079). `ROTATE_ELEMENTS` was
weighed: it turns by a given angle about a vertical axis, every element by the same amount, and this turns
each element by its own error onto the nearest axis, refusing lines that are off on purpose. Folding the
measuring into it would give one card two jobs, and it is PROVEN. `SNAP_TO_GRID` moves points onto a grid's
cells and is not this either.

**Measured without Revit, 2026-10-12.** Every Revit API member used was read off `RevitAPI.xml` for all eight
releases; it compiles on all eight and passes the author gate; the job file reads `1 WOULD RUN` under
`batch-prove --dry-run`. **Nothing below has run in Revit.**

**What the code assumes and only Revit can say:** that turning a wall, grid or reference plane about its
start by a few hundredths of a degree clears the warning rather than moving it to a joined neighbour; that
room separation and area boundary lines, which are model curves, turn the same way; and that a sketch line
is recognised by its category and left alone.

Never on a working project. With `HERON_CLIENT_ID=heron-pc`, `--session <process id>` when two Revits are
connected, and `< /dev/null` on every line.

| # | Run | Look for |
|---|---|---|
| **DK1** | Arrange on **Revit 2024**: the scratch project the header of [`gap-fill-off-axis-2026-10-12.yaml`](../../tools/jobs/gap-fill-off-axis-2026-10-12.yaml) describes, saved as **Heron Off Axis Test** | Manage > Warnings shows "slightly off axis" for the two Level 1 walls and nothing for Level 2 |
| **DK2** | `python tools/batch-prove.py tools/jobs/gap-fill-off-axis-2026-10-12.yaml`, PROJECT-TITLE filled | positive: `straightened` 2. negative: `straightened` 0, the 30-degree wall in `tooFarOff`, the east-west wall in `alreadyOnAxis`. The Level 1 warnings still there afterwards - rollback has failed on this PC before (BD1) |
| **DK3** | By hand through `revit_change`, after `SELECT_WITH_WARNINGS` for the off-axis warning, positive kept | Manage > Warnings no longer lists the two walls; each wall's start point unchanged to the millimetre **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION n/a.** `SELECT_WITH_WARNINGS` (retired into `read-model-warnings`) moved on since this check was written. It was merged on 2026-11-01 (commit d0d7ca68, #777); find the off-axis warning with `read-model-warnings`. |
| **DK4** | Add a grid, a detail line, a reference plane, a room separation line and an area boundary line, each drawn 0.02 degrees off; run on all five | `straightened` 5 and their warnings gone. Record any that Revit would not turn |
| **DK5** | Join a third wall to the end of a Level 1 wall, then straighten the first | record whether the joined wall's end followed; `report` says the join may carry it |
| **DK6** | A floor whose sketch has one line slightly off; run on the floor's sketch lines | each named in `notStraightened` as a line inside a sketch, nothing changed |
| **DK7** | DK2 on **Revit 2020** and **2027** | the same answers. Compiled on all eight releases; what Revit DOES was measured on none |
| ~~**DK8**~~ | The signature, on the owner's word only, after DK2, DK3 and DK4 | `python brain/heron_validate.py accept straighten-off-axis-lines --by "Ajmal PS"` **PASSED - matched 2026-12-03 (R3, a cloud session, no Revit) to the result already recorded; nothing was run again.** `straighten-off-axis-lines` is PROVEN at version 1 and has not moved (proof 2026-10-18, signed; commit 73408ddf). |

### Ready to run (2026-12-09)

*Written in a cloud session with no Revit (J11, issue #993). Nothing here has been run; no result is claimed.*
`straighten-off-axis-lines` is PROVEN at version 1 on Revit 2020 (Project1), so every row here is either a
release proof (D-131) or a look in Revit. Ask to Keep **on** for DK3 to DK6 so Revit shows Keep or Discard.

| # | Do | Look at | PASS | FAIL |
|---|---|---|---|---|
| DK1 | Make *Heron Off Axis Test* as the header of [`dk-ready-revit2024-2026-12-09.yaml`](../../tools/jobs/dk-ready-revit2024-2026-12-09.yaml) says, on Revit 2024; save it | Manage > Warnings | "slightly off axis" on the two Level 1 walls, nothing on Level 2 | no warning - the walls were drawn on the axis; redraw them |
| DK2 | `python tools/batch-prove.py tools/jobs/dk-ready-revit2024-2026-12-09.yaml --release 2024 --session <pid>` then `python brain/heron_validate.py review straighten-off-axis-lines@2024` | the report, then Manage > Warnings | `PASS`; positive `straightened` 2; negative 0 with the 30-degree wall in `tooFarOff`; both warnings still listed afterwards | any other verdict, or the warnings gone (rollback failed - BD1) |
| DK3 | In the chat: *"Show me the slightly off axis warnings in this model."* then *"Straighten those walls onto the axis."* - press **Keep** | Manage > Warnings; each wall's start point in Properties or by a dimension | the two walls gone from Warnings; each start point unchanged to the millimetre | a warning left, or a start point moved |
| DK4 | Draw a grid, a detail line, a reference plane, a room separation line and an area boundary line, each 0.02 degrees off. Select them and type: *"Straighten the selected lines onto the axis."* - **Keep** | the answer; Manage > Warnings | `straightened` 5; their warnings gone. Write down any kind Revit would not turn | fewer than 5 with no reason named |
| DK5 | Join a third wall to the end of one Level 1 wall. Select the first wall: *"Straighten this wall onto the axis."* - **Keep** | the joined wall's end | write down whether it followed; the answer says the join may carry it | the joined wall left with a gap and the answer silent about joins |
| DK6 | A floor whose sketch has one line slightly off. Edit its boundary, select that sketch line, finish, then select the floor: *"Straighten the floor's sketch lines onto the axis."* | the answer; the floor | the line named in `notStraightened` as inside a sketch; nothing changed | the sketch line turned |
| DK7 | Revit 2027, the same model rebuilt or upgraded: `... --release 2027 --session <pid>` (same file), then `review straighten-off-axis-lines@2027`. Revit 2020 is the proof's own release - nothing to run | the report | the same answers as DK2 | any difference - record it |

### Run on Revit 2024, 2026-12-27

Cards from main `dba1e2284`, on a new scratch model that was not saved as proof of anything; not workshared. Run by the session that had Revit open and
reported to the one that wrote this page, which had none. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| DK2 | **Part, PASS**, not the job file: a wall 0.019 degrees off straightened and read back; one on its axis and one 32 degrees off left alone | the job file, and the warnings after it |
| DK4 | **Part, PASS**, a detail line and a room separation line | a grid, a reference plane, an area boundary line |
| DK5 | **Part, written down:** the joined wall's end followed | whether the answer says the join may carry it |

Nothing here signs or promotes anything.

### Later run on Revit 2024, 2026-12-27 (evening)

Main `7e257f02e`, a scratch project. No proof: nothing is signed or promoted.

| ID | Result | Left |
|---|---|---|
| DK4 | **Part, PASS.** A grid drawn 0.020 degrees off was straightened and read back | an area boundary line; a reference plane - NOT RUN, the plane tool takes distances from a datum so no slanted plane was made |
| DK6 | **PASS.** Five sketch lines of a floor: NOTHING CHANGED, each *left alone - a line inside a sketch - change it in sketch mode* | - |
