# Needs checking — Group QJ

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone. **The
> register's rules, and every group's place in it, are on that page.** A new row for this group goes in
> this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads it back
> into the register for every tool that reads it, so a row here is seen exactly as it was seen there.

## Group QJ - REPORT_ROOF_REACH: does one roof reach another, measured with rays and changed nothing; and a duct's and a pipe's offset written by WRITE_ELEMENT_PARAMETERS - DRAFT until proved (2026-11-24)

**Tracked as GitHub issue [#906](https://github.com/Ajmalpshaik/Heron-AI/issues/906) since 2026-11-24** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Written back 2026-12-27, read on the card files - nothing was run in Revit.** Today: `report-roof-reach`
PROVEN, version 2; `write-element-parameters` DRAFT, version 11. Where this page gives a card named here
another status or version, that was true when it was written. No check is struck by this: a card's proof is
one recorded run, and each row asks its own.

**Why:** two issues decided and routed in one change (session S14, 2026-11-24, on the owner's word that day:
*"research these two and design the answer yourselves"*).

- Row [5b-1953](../fragment-issues/row-5b-1953.md), GitHub issue
  [#1187](https://github.com/Ajmalpshaik/Heron-AI/issues/1187): asked *"does this roof reach the other roof"*,
  every backend answered `EXTEND_ROOF_TO_ROOF`, a write, and no read answered it. `MEASURE_DISTANCE` measures
  between bounding boxes, and a main roof's box takes in the space under its slopes, so a wing roof that stops
  short would read 0 mm, touching. The new card
  [`report-roof-reach`](../../brain/fragments/report-roof-reach/fragment.yaml) (`REPORT_ROOF_REACH`, DRAFT v1)
  measures what the question means: `EXTEND_ROOF_TO_ROOF`'s rays from each end of each roof to the other roof's
  upper face, and Revit's Boolean of the two solids for an overlap, changing nothing. Written in a cloud
  container with no Revit; it compiles on 2020 to 2027 (`tools/check-fragments-compile.py`, 2026-11-24).
  **Nothing of it has run in Revit.** No add-in code changed: the card travels as source.
- **2026-12-01, version 2** ([row 5b-2074](../fragment-issues/row-5b-2074.md), issue
  [#1484](https://github.com/Ajmalpshaik/Heron-AI/issues/1484)): on 2026-11-27 (Revit 2020) the negative gave the right
  rightly - *"NOT MEASURED"*, `meets` 0, `gapMm` NaN - and the proof judge read NaN as a measurement. `gapMm` is now
  text, **empty when nothing was measured** (`"0"` for an overlap, the millimetres otherwise), so the negative reads
  as empty and a real gap still counts. The C# moved, so the card is DRAFT at version 2 and **QJ1 to QJ4 are owed
  again on the new version** - above all QJ2, where `gapMm` must read empty. **Not run in Revit.**
- Row [5b-1944](../fragment-issues/row-5b-1944.md), GitHub issue
  [#1169](https://github.com/Ajmalpshaik/Heron-AI/issues/1169): setting a run's offset from its level is
  `WRITE_ELEMENT_PARAMETERS`' job - the offset is one parameter, the built-in `RBS_OFFSET_PARAM`, called
  *Offset* or *Middle Elevation* in Properties as the release names it - and asking it is
  `READ_ELEMENT_LEVEL`'s, which reads that built-in. The write's proof never named that parameter. Its C# did
  not change here; **QJ5 to QJ7 are the PC run row 5b-1944 owed**, folded into this group.

**The models are scratch copies, never working models.** QJ1 to QJ4: *roofjoin-oy*, built for
[Group OY](group-oy.md) (OY1), arranged as the card's `tests/cases.yaml` says. QJ5 to QJ7: any scratch project
with one straight duct and one straight pipe on Level 1, nothing connected to either. Any release - **write
down which, and the name Properties gives the offset on it** (*Offset* or *Middle Elevation*): which release
renamed it was not settled in the cloud.

**Matched to the recorded proofs, 2026-12-03 (session R8, a cloud session with no Revit; issue #906).** Every item below was read against `main` at `e6d56b1`. Nothing is struck. QJ1 to QJ4 belong to `report-roof-reach`, DRAFT at version 2 with no proof block at all. QJ5 to QJ7 belong to `write-element-parameters`, PROVEN at version 7, whose proof (2026-11-16, Revit 2024) never set a duct's or pipe's offset - the point of row 5b-1944. All seven are still owed, unchanged.

| ID | Do this | Pass looks like |
|---|---|---|
| **QJ1** | *THE CASE THAT MATTERS, RUN FIRST.* The wing roof and the main roof selected, view3d {3D}: *"does this roof reach the other roof"*. Then `MEASURE_DISTANCE` on the same two, and write both answers down | `meets` 0; `gapMm` more than 3000 and less than 7000; the first finding *"NO - the end of roof by extrusion ... stops short of roof by footprint ..."*. **Not 0 and not touching** - `MEASURE_DISTANCE` on the same pair is expected to say 0, box to box. The same distance `EXTEND_ROOF_TO_ROOF` says for this pair without `maxExtendMm` **Proof read 2026-12-03 (R8, a cloud session, no Revit) - still owed.** `report-roof-reach` is DRAFT at version 2 and has no proof block. The only Revit sighting is the 2026-11-27 Revit 2020 run named in the Why above, and that was version 1, the negative (QJ2) only. Nothing answers QJ1 on version 2. **NOT RUN 2026-12-03 (owner's laptop, a local session) - the model is gone.** `%TEMP%\heron-work\runs-1121\roofjoin-oy.rvt` is no longer on this PC (the `runs-1121` folder was cleared), so QJ1 to QJ4 wait for *roofjoin-oy* to be built again as [Group OY](group-oy.md)'s 2026-11-21 run did - two of its steps are DRAFT cards' one kept run, so the rebuild is the owner's call. |
| ~~**QJ2**~~ | ~~*Negative.* The far roof and the main roof selected, {3D} | `meets` 0, `gapMm` empty (version 2: text, empty when nothing was measured; version 1 said NaN - row 5b-2074); *"NOT MEASURED - no end of either roof faces the upper face of the other ... not the same as the roofs being apart"* - never *"NO"* with a gap **Proof read 2026-12-03 (R8, a cloud session, no Revit) - still owed.** Version 1 gave the right words on Revit 2020 on 2026-11-27 but `gapMm` read NaN (row 5b-2074). The fix - `gapMm` empty text - is version 2 and has not run in Revit. This is the item that decides it. **SETTLED - audit 2026-12-09 (A25, a cloud session, no Revit), from the proof on main:** `report-roof-reach` version 2 is PROVEN, signed Ajmal PS 2026-12-05 (Revit 2024 24.3.60.12, *S1205 Blank*, session 9636), and its proof's negative is this item: two roofs in {3D}, `meets` 0, `gapMm` empty, *"NOT MEASURED - no end of either roof faces the upper face of..."* - row 5b-2074's NaN is gone. Run on *S1205 Blank*, not this group's *roofjoin-oy* rig.~~ |
| **QJ3** | *Negative.* (a) The wing roof alone. (b) The QJ1 pair with the main roof hidden in {3D} - put it back after | (a) *"Nothing was measured: ... it takes exactly TWO roofs, and 1 were selected"*, since version 3 *"and 1 roof(s) were selected"*. (b) *"NOT MEASURED ... Is the other roof showing in that view"* **Proof read 2026-12-03 (R8, a cloud session, no Revit) - still owed.** No proof block on the card (DRAFT version 2); neither refusal has been seen in Revit. |
| **QJ4** | *Overlap.* In a copy saved as *roofjoin-qj-met*, `EXTEND_ROOF_TO_ROOF` on the QJ1 pair with `maxExtendMm` 10000, KEPT; then this card on the same pair | `meets` 1, `gapMm` 0; *"YES - ... already overlap"* and the report's *"OVERLAP - ... m3"*. Edit > Undo shows no entry from this card's run **Proof read 2026-12-03 (R8, a cloud session, no Revit) - still owed.** No proof block on the card (DRAFT version 2); no overlap case has been run. |
| **QJ5** | *Row 5b-1944's owed run.* The duct selected: `WRITE_ELEMENT_PARAMETERS` with `parameterName` the name Properties shows for the offset on this release and `value` 2700 | `written` 1; Properties shows the duct at 2700 mm from its level, both ends moved together; one entry in the undo list **Proof read 2026-12-03 (R8, a cloud session, no Revit) - still owed.** `write-element-parameters` is PROVEN at version 7 (signed 2026-11-16, Revit 2024, Heron OB Test), and that proof does not answer this item: its positive set a material name on one selected element (`written 1`), its negative was Columns with `Top Level` (`ambiguous 1`). Neither named a duct's offset, which is the gap row 5b-1944 records. Its routing sentences for this job were added 2026-11-23/24 (words only; the card is still version 7). **RUN 2026-12-04 night on Revit 2020 and a CONNECTED duct (not this group's rig, which is not open) - NOT WRITTEN, rolled back.** Session 17256, `write-element-parameters` v8 (signed tonight), scratch *P1102 MEP*, Supply Air duct 404243 by id. `parameterName` "Offset", 2700: `absent` [404243], *"1 element(s) have no parameter called 'Offset' ..."* - Revit 2020's duct does not show it by that name to the card. `{RBS_OFFSET_PARAM}`, 2700: `operation_failed`, Revit would not keep it - *"The duct/pipe has been modified to be in the opposite direction causing the connections to be invalid." (2 times, 2 elements, element ids 478969, 531040)*, the whole job rolled back. A duct joined into a network is the wrong case for this row; it still needs the rig's free duct. **Same night, the name read:** `read-element-parameters` on duct 404243 and pipe 530187 finds **"Middle Elevation"** (404243: 3063, 530187: 2952) and no "Offset" or "Start Offset" - this Revit 2020 build (20191106_1200) already calls it Middle Elevation. `read-element-parameters` also reads `{RBS_OFFSET_PARAM}` as absent on both, while `write-element-parameters` takes that spelling (QJ6 wrote it): the two cards do not read the built-in form alike. |
| **QJ6** | The pipe selected: the same card with `parameterName` `{RBS_OFFSET_PARAM}` (the built-in, whatever the release calls it) and `value` 2900. Then `READ_ELEMENT_LEVEL` on the pipe | `written` 1; Properties 2900 mm; `READ_ELEMENT_LEVEL` `offsetMm` 2900 **Proof read 2026-12-03 (R8, a cloud session, no Revit) - still owed.** Same as QJ5: no recorded run set a pipe's `{RBS_OFFSET_PARAM}`, and `read-element-level` has no run on it either. **RUN 2026-12-04 night on Revit 2020 (*P1102 MEP*, pipe 530187, *Pipe Types: Standard*, 20 mm) - WRITTEN AND READ BACK, rolled back; Properties and `READ_ELEMENT_LEVEL` NOT run.** `write-element-parameters` v8, `{RBS_OFFSET_PARAM}`, 2900: `written` 1, *"the one element this run changed that Heron read back reads as it did before it"* after the rollback. Revit raised and Heron dismissed *"The Tap must be attached to duct."* on 404240, 404244 and 404371 - three duct taps that come back on every write tried in this model tonight, so they look like the model's own, not this write's. |
| **QJ7** | *Negative.* The duct selected, `parameterName` the name the OTHER releases use (*Offset* where Properties says *Middle Elevation*, or the reverse), `value` 3100 | Expected: nothing written - the element in `absent`, the duct still at 2700. If something WAS written, write down which parameter moved: that is a finding for row 5b-1944, not a pass **Proof read 2026-12-03 (R8, a cloud session, no Revit) - still owed.** Same as QJ5: no recorded run asked a duct for the other release's offset name. |

### Ready to run (2026-12-09)

Prepared 2026-12-09 in a cloud session with no Revit (J31) - **NOT RUN, nothing here is a result.** Write each
result into its row above with the release, the model and the date.

**Job files first** (rolled back, no Keep box):

- QJ1 and QJ3 (a): `python tools/batch-prove.py tools/jobs/qj-roof-reach-roofjoin-oy-revit2020-2026-12-09.yaml --release 2020 --session <2020 pid> --report <json>` - on *roofjoin-oy* built again on Revit 2020 (the file's header has the recipe; rebuilding it is the owner's call).
- QJ5 and QJ7: `python tools/batch-prove.py tools/jobs/qj-duct-offset-write-revit2020-2026-12-09.yaml --session <2020 pid> --report <json>` - on the one-duct, one-pipe rig, nothing connected.

Dry-run each first (same command with `--dry-run` in place of `--session ... --report ...`).

**Then in the chat** (Ask to Keep ON, so every change waits for Keep or Discard):

| Check | Type in the chat | Look at | Pass | Fail |
|---|---|---|---|---|
| QJ1 (the second half) | Select the wing roof and the main roof. *"Measure the distance between these two roofs."* | The distance `MEASURE_DISTANCE` gives | About 0 mm (box to box) - write it beside the job file's `gapMm` | Not a failure of this card either way: write both numbers down |
| QJ3 (b) | In {3D}, select the main roof, Hide in View > Elements. In the Level 2 plan (where it still shows) select the wing roof, Ctrl-click the main roof, then: *"Does this roof reach the other roof, in the 3D view {3D}?"* Then in {3D} Reveal Hidden Elements and Unhide the main roof | The first finding | *"NOT MEASURED ... Is the other roof showing in that view"*, `gapMm` empty | *"NO"* with a gap, or a number |
| QJ4 | Save As *roofjoin-qj-met*. Select the wing and the main roof: *"Extend the wing roof to meet the main roof, max extend 10000 mm."* - press **Keep**. Then with the same two selected: *"Does this roof reach the other roof?"* Then open Edit > Undo's list | The answer, then the undo list | `meets` 1, `gapMm` 0, *"YES - ... already overlap"* and the report's *"OVERLAP - ... m3"*; the undo list's top entry is the extend, nothing from the read | `meets` 0, or an undo entry from the read |
| QJ5 (the look) | After the job file: select the duct, *"Set this duct's Middle Elevation to 2700."* (on a release where Properties says *Offset*, say Offset) - press **Keep** | Properties, both ends, Edit > Undo's list | `written` 1; Properties 2700 mm from Level 1; both ends at the same height; ONE new undo entry | Any other number, one end only, or two entries |
| QJ6 | Select the pipe: *"Set the parameter {RBS_OFFSET_PARAM} of this pipe to 2900."* - press **Keep**. Then *"What level is this pipe on, and at what offset?"* | Properties, then the read's `offsetMm` | `written` 1; Properties 2900 mm; `READ_ELEMENT_LEVEL` `offsetMm` 2900 | Any other value, or `absent` |

Undo each kept change with Revit's Undo when the row is written down; never a second change to reverse it.
