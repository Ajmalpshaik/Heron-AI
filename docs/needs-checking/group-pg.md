# Needs checking — Group PG

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone. **The
> register's rules, and every group's place in it, are on that page.** A new row for this group goes in
> this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads it back
> into the register for every tool that reads it, so a row here is seen exactly as it was seen there.

## Group PG - REPORT_ROOF_SLOPES, the pitch of each roof read edge by edge, changing nothing - DRAFT until proved (2026-11-21)

**Tracked as GitHub issue [#1202](https://github.com/Ajmalpshaik/Heron-AI/issues/1202) since 2026-11-21** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** row [5b-1940](../fragment-issues/row-5b-1940.md), GitHub issue
[#1161](https://github.com/Ajmalpshaik/Heron-AI/issues/1161): asked *"what pitch is this roof"* or *"how steep is this
roof"*, every backend answered `SLOPE_ROOF_EDGES`, a write: no read in the library read a roof's slope edge by edge
(`READ_ELEMENT_PARAMETERS` reads the roof's one Slope parameter, and a roof by extrusion has none). The
new card [`report-roof-slopes`](../../brain/fragments/report-roof-slopes/fragment.yaml) (`REPORT_ROOF_SLOPES`, DRAFT
v1) reads a roof by footprint's footprint lines - which define slope, and each one's slope in degrees and as a rise
over a run - and a roof by extrusion's profile lines, each from level. Written in a cloud container with no Revit; it
compiles on 2020 to 2027 (`tools/check-fragments-compile.py`, 2026-11-21). **Nothing here has run in Revit.** No
add-in code changed: the card travels as source.

**The model is a scratch copy, never a working model** - *roofjoin-oy*, built for [Group OY](group-oy.md) (OY1), with
one roof more: a flat roof by footprint, no edge Defining Slope. The arrangement is in the card's `tests/cases.yaml`.
A read: nothing is changed, and the undo list gains no entry. Any release; the one the owner's runs use first.

**Matched to the recorded proofs, 2026-12-03 (session R6, a cloud session with no Revit; issue #1202).** `report-roof-slopes` has since moved to version 2 and is PROVEN (signed 2026-11-27, Revit 2020, Night OU21). Struck: PG1 - the proof's negative is this item's case. PG2 to PG5 are still owed: that proof read one roof by extrusion and two walls, and none of the footprint-roof, flat-roof, slope-arrow or nothing-selected cases. Run those on version 2. Nothing was run again.

| ID | Do this | Pass looks like |
|---|---|---|
| ~~**PG1**~~ | *Negative - THE FIRST CASE TO RUN.* Only a wall selected - no roof. **`roofjoin-oy` has no wall (OY1 draws none): draw one wall in the copy first, away from the roofs, and save** (row 5b-1973) | `roofsRead` 0, `report` empty; findings *"No roof by footprint or by extrusion is among the elements selected, so no slope was read"* and *"Walls <id> is not a roof, so it was left out"* **Proof read 2026-12-03 (R6, a cloud session, no Revit) - PASSED.** Matched to the `report-roof-slopes` version 2 proof (signed 2026-11-27 by Ajmal PS), Revit 2020, Night OU21, rolled back; nothing was run again. It selected two walls (345441, 345443) and no roof: `roofsRead 0`, `report` empty, `skippedRoofs 0`, and the findings *"No roof by footprint or by extrusion is among the elements selected ..."*, *"Walls 345441 is not a roof, so it was left out"* and the same for 345443 - this item's pass, on the card's current version. It ran on Night OU21, not `roofjoin-oy`; the pass does not depend on the model. |
| **PG2** | *The units case.* The main roof selected. Before the run, Edit Footprint and write down each line's Defines Slope and Slope, then Cancel | `roofsRead` 1; the two long sides *"slopes at 30 degrees (rise 0.577 per 1 of run)"* - **30 degrees, not 0.577 called an angle**; the two ends *"defines no slope"*; each line's length (12000 and 8000 mm); line for line as written down **Proof read 2026-12-03 (R6, a cloud session, no Revit) - STILL OWED.** The card is now at version 2 and PROVEN (2026-11-27), but its positive read a roof by EXTRUSION (two profile lines, each *"at 15.8 degrees (rise 0.283 per 1 of run)"*), not the main roof by footprint. The units case - a footprint line's Defines Slope and Slope read as 30 degrees, not 0.577 called an angle - has not run on any version. |
| **PG3** | *Positives.* (a) The wing roof (by extrusion). (b) The flat roof. (c) A wall and the main roof | (a) its two profile lines each *"at 30.01 degrees"* (1155 over 2000 mm). (b) *"0 of its 4 footprint lines define slope - no line sets a slope ..."*, never *"flat"*. (c) `roofsRead` 1 and *"Walls <id> is not a roof, so it was left out"* **Proof read 2026-12-03 (R6, a cloud session, no Revit) - STILL OWED.** (a) is answered in kind only: version 2's proof read a roof by extrusion at 15.8 degrees (rise 0.283), which agrees with itself, but it is another roof from the wing roof (30.01 degrees over 2000 mm), so it is not struck. (b) the flat roof and (c) a wall with the main roof have not run. |
| **PG4** | *Negative - a slope arrow.* A roof by footprint with no line Defining Slope and a slope arrow (Level at Tail 0, Height Offset at Head 1000 mm) | *"0 of its 4 footprint lines define slope - no line sets a slope; a slope arrow ... is not read here"* - not *"flat"*, no pitch made up. Write down whether the arrow's line was listed among the footprint lines **Proof read 2026-12-03 (R6, a cloud session, no Revit) - STILL OWED.** No run is recorded: the slope-arrow roof was not asked in version 2's proof. |
| **PG5** | *Nothing selected* | Every roof by footprint and by extrusion in the model read, any roof modelled in place named as not read, and the finding says *"every roof in the model, as none was selected"*; Edit > Undo shows no entry from the run **Proof read 2026-12-03 (R6, a cloud session, no Revit) - STILL OWED.** No run is recorded: version 2's proof selected elements both times, so *nothing selected* has not run. |

### Ready to run (2026-12-09)

Written by session J23 in a cloud session with **no Revit - nothing here has run**. The model is `roofjoin-oy`,
Revit 2024 (the card is PROVEN on Revit 2020, so these runs are its Revit 2024 entry). Draw ONE wall away from the
roofs and save first (row 5b-1973). Each is a read: Edit > Undo gains nothing.

- **PG2 (batch).** Before the run: select the main roof, Edit Footprint, write down each line's Defines Slope and
  Slope, then Cancel. Then `python tools/batch-prove.py tools/jobs/pk-pg-oy-roofjoin-oy-revit2024-2026-11-21.yaml
  --release 2024 --only report-roof-slopes` (passed `--dry-run`, WOULD RUN, 2026-12-09). **Pass:** the job's note
  and PG2's row - the long sides *"slopes at 30 degrees (rise 0.577 per 1 of run)"*. **Fail:** 0.577 called an
  angle, or a line that does not match what you wrote down.
- **PG3 (chat).** Select only the wing roof and type *"What pitch is this roof?"* - then the flat roof alone, then a
  wall and the main roof together. **Pass:** each as PG3's row says; the flat roof *"0 of its 4 footprint lines
  define slope"*, never *"flat"*. **Also write down** which tool the chat chose: it should be `REPORT_ROOF_SLOPES`,
  a read - `SLOPE_ROOF_EDGES` (a write) is the row 5b-1940 fault coming back.
- **PG4 (chat).** Make the slope-arrow roof by hand as PG4 says (no line Defining Slope; arrow Level at Tail 0,
  Height Offset at Head 1000 mm), save, select it, type *"What pitch is this roof?"* **Pass:** PG4's row, no pitch
  made up. **Write down** whether the arrow's line was listed.
- **PG5 (chat).** Esc twice so nothing is selected, type *"What pitch are the roofs in this model?"* **Pass:** every
  roof by footprint and by extrusion read, the finding *"every roof in the model, as none was selected"*, and
  Edit > Undo shows nothing from the run.
