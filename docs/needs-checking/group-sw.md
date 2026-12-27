# Needs checking — Group SW

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group SW - CREATE_FAMILY_REFERENCE_LINE version 1 turns an elbow's end on a reference line, and CREATE_FAMILY_FORMS version 6 sketches on its planes - PROVEN ON REVIT 2024 (2026-12-12), Revit 2020 owed

**Tracked as GitHub issue [#2003](https://github.com/Ajmalpshaik/Heron-AI/issues/2003) since 2026-12-12** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Written back 2026-12-27, read on the card files - nothing was run in Revit.** Today:
`create-family-reference-line` PROVEN, version 1; `create-family-forms` DRAFT, version 8. Where this page
gives a card named here another status or version, that was true when it was written. No check is struck by
this: a card's proof is one recorded run, and each row asks its own.

**Why:** [row 5b-2256](../fragment-issues/row-5b-2256.md). Ajmal PS's threaded elbow turned its second end on an
angled reference plane, *End 2 Square Angle = 135° - Angle*, which jammed once it reached 90 degrees. Revit's own
elbows turn the end on a reference line instead. [`create-family-reference-line`](../../brain/fragments/create-family-reference-line/fragment.yaml)
(new, DRAFT) makes one in the floor plan nearest the family's level, its start locked to two crossing upright
planes, its angle to a named plane labelled with an Angle parameter and, optionally, its length with a Length
parameter - each step read back after a regenerate, because without one the label turned the line round to
point the other way in two of three trial runs. It names the line's four work planes (Start, End, Flat,
Upright). [`create-family-forms`](../../brain/fragments/create-family-forms/fragment.yaml) version 6 takes
*"Reference Line <id> End"* (or Start, Flat, Upright) as a `workPlane`, while the plane faces an axis - a
profile is written in the model's own coordinates - and refuses it, naming the way it faces, when it does not.
`ADD_FAMILY_CONNECTOR` did not change: its `form=` and `facing=` route puts the connector on the hub's end face,
which turns with the line. Both cards compile on Revit 2020 to 2027 (`tools/check-fragments-compile.py`,
2026-12-12).

**Where:** Revit 2024, session 9524, add-in 0.5.0.0. **A scratch copy, never the owner's elbow file:**
`%TEMP%\heron-work\rl\RL Elbow Line.rfa`, a disk copy of his saved `TRG_PFT_Elbow_Threaded.rfa`. On it, KEPT
before SW1: *SW Angle* (Angle) = 90, *SW End Length* = *Center to End*, *SW Hub Radius* = *Fitting Outside
Radius*, *SW Bore Radius* = *Fitting Inside Diameter* / 2.

**One job file for the proof:** [`tools/jobs/reference-line-sw-2026-12-12.yaml`](../../tools/jobs/reference-line-sw-2026-12-12.yaml).

| ID | Do this | Pass looks like |
|---|---|---|
| **SW0** | On the copy, KEPT: *SW Proof Angle* (Angle) = 45 and *SW Proof Length* (Length) = 40, labelling nothing | Both read back, nothing labelled with them |
| **SW1** | **The line, the hub and the connector KEPT, then turned.** `try-once` the line at *SW Angle* 90, length 28.5 labelled *SW End Length*; `try-once` CREATE_FAMILY_FORMS, a ring 20.1 / 16.7 mm on *"Reference Line <id> End"*, 14.7 mm back toward the start; LABEL_FAMILY_RADIUS both circles; ADD_FAMILY_CONNECTOR on the ring, `facing=back`, *Nominal Diameter*. Then SET_FAMILY_TYPE_VALUES *SW Angle* 60, 45, 22.5, 11.25, 90 and *Nominal Diameter* 15, 50, 25, with REPORT_FAMILY_FORMS and REPORT_FAMILY_CONNECTORS after each | At every angle the connector sits at (L cos a, L sin a) and points along the line; the ring turns with it; the two forms the line does not carry read exactly the same; back at 90 everything reads as before; the size flex moves the ring and the connector with *Nominal Diameter* |
| **SW2** | **Not square.** *SW Angle* 60, then CREATE_FAMILY_FORMS on the line's End plane, rolled back; *SW Angle* back to 90 | Refused, naming the way the plane faces and saying to build at a square angle, nothing built |
| **SW3** | **The proof legs, rolled back.** The job file | The line: four `labelled` lines, start locked to both planes, angle 45 and length 40 labelled; negative (start X 10) refused, nothing made. The forms: two extrusions, one on the line's End plane and one on *Center (Front/Back)*; negative (the hub's id as a reference line) refused, nothing built |
| **SW4** | **Revit 2020** (D-131) | SW1 to SW3 and SW5 answer the same |
| **SW5** | **Forms version 6 on every plane the line names, and the other kinds.** Rolled back, at 90: an extrusion each on the line's Start, Flat and Upright planes, a revolve on *Center (Front/Back)*, a blend on *Ref. Level* | Each built where its numbers put it, nothing refused |
| **SW6** | **FLEX_FAMILY**, rolled back: *SW Angle* 60, 45, 22.5, 11.25, 90, *Nominal Diameter* 15, 50, 25 | Every labelled size reads its parameter in every trial; the family back where it started |
| **SW7** | **The tie, after the review.** At exactly 90 the line is 90 degrees from both sides of its plane; the side the angle is measured from must not come from the template's plane normal. Rolled back: angle 90 from *Center (Front/Back)*, then 0 from *Center (Left/Right)*, a parameter holding 90 | Measured from the plane's +X side, then its +Y side, said in `labelled` |

**Promotion waits on SW1 to SW3, SW5, SW6 and SW7.** SW4 is wanted but does not hold it back. The owner signs (D-30); nobody else may.

## Run 2026-12-12 - Revit 2024, session 9524, add-in 0.5.0.0

| ID | Result |
|---|---|
| SW0 | **Done.** Both added and set, read back: *SW Proof Angle* = 45 degrees, *SW Proof Length* = 40 mm. The reply also said *"10 elements were deleted on the chat's word"* - every SET_FAMILY_TYPE_VALUES and LABEL_FAMILY_RADIUS reply on this copy said 10 to 16 elements deleted. It looks like Revit's own regeneration counted as deletions, the over-count of [row 5b-2158](../fragment-issues/row-5b-2158.md) (issue #932, its cause owed as QW6) - by its look, not traced; every form and the connector read back unchanged, and SW6 found all 12 labelled sizes still there |
| SW1 | **PASS.** Line `58f61138-...-00000efd` KEPT (its one try-once, no box - Ask to Delete off), X 0, Y 0 to X 0, Y 28.5, both locks, *SW Angle* and *SW End Length* labelled. Ring `fd0f4315-...-00000f2c` KEPT (CREATE_FAMILY_FORMS's one try-once for version 6): X -20.1..20.1, Y 13.8..28.5. Both radii labelled. Connector at X 0, Y 28.5 pointing +Y, 25 mm. Turned: 60 degrees - connector X 14.3, Y 24.7, pointing (0.5, 0.866); 45 - X 20.2, Y 20.2, (0.707, 0.707); 22.5 - X 26.3, Y 10.9, (0.924, 0.383); 11.25 - X 28, Y 5.6, (0.981, 0.195); 90 - X 0, Y 28.5, +Y, the ring back at X -20.1..20.1, Y 13.8..28.5. The hub-1 extrusion (X -28.5..-13.8) and the bend revolve (X -13.8..24.3, Y -20.1..22) read the same at every angle. *Nominal Diameter* 15 - connector 15 mm at Y 22.4; 50 - 50 mm at Y 42.7; 25 - back to Y 28.5, every form as before |
| SW2 | **PASS.** Refused: *"the reference line's End plane faces (0.5, 0.866, 0) now ... set the line's angle to a square one in Family Types (90 for an elbow's end), build, then set it back"*, nothing built; *SW Angle* read back 90 after |
| SW3 | **PASS**, `tools/batch-prove.py`, every leg rolled back. The line: from X 0, Y 0 to X 28.28, Y 28.28, four `labelled`; negative refused *"The start (X 10, Y 0, Z 0 mm) is 10 mm off "Center (Left/Right)""*. The forms: X -8..8, Y 23.5..28.5 on the line's End plane and X 90..110, Y 0..20 on *Center (Front/Back)*; negative refused *"is not a reference line of this family"*. Both drafts wait in `brain/proof-drafts/` for the owner |
| SW4 | **NOT RUN** - no Revit 2020 on the owner's PC this day |
| SW7 | **PASS**, after the review's fix to the C# (SW3 then run again on it: PASS, both legs). *"angle 90 degrees from "Center (Front/Back)", measured from its +X side - a smaller value turns the line toward +X"*; from *Center (Left/Right)*, *"measured from its +Y side"*. The KEPT SW1 line, made before the fix, measures from +X too - its 60 degrees went to X 14.3 |
| SW5 | **PASS**, one call, rolled back. Start: X -8..8, **Y 0..5**, Z -8..8 for startMm 0, endMm 5 - so on the line's planes, as on every plane, startMm/endMm run along the model's positive axis the plane faces, though the line card's workPlanes reply prints Start as facing (0, -1, 0) (written into the forms card's contract note; measured with the line at 90, running +Y only). Flat: X -5..5, Y 5..15, Z 0..5. Upright: X 0..5, Y 5..15, Z -5..5. Revolve on *Center (Front/Back)* about X 50: X 20..80, Y -30..30, Z 0..20. Blend on *Ref. Level*: X 200..240, Y 0..40, Z 0..30. Version 5's revolve and blend paths are unchanged |
| SW6 | **PASS**, rolled back: in all 8 trials *"12 of 12 driven sizes read their parameters"*, and *"every solid where it started"* after. The jam of row 5b-2256 - a dimension reading 45 where the parameter held 75 - did not come back. **How SW1 flexed, and why:** the brief named FLEX_FAMILY on *Angle*; SW1 used SET_FAMILY_TYPE_VALUES on *SW Angle* so that every form and the connector could be read back, KEPT, after each value - FLEX_FAMILY reads one box for the whole family. On this copy *SW Angle* is not tied to *Angle* (the bend revolve still follows *Angle*); in the owner's elbow it would be a formula, *SW Angle = Angle* |

**PROVEN** 2026-12-12 on the owner's word typed in the proving session ("Yes, sign them", then "Done, push and merge"): both proofs signed Ajmal PS, both cards raised by his own run. **Still owed:** Revit 2020 (SW4, D-131). The scratch copy is saved on disk and **still open in Revit**: CLOSE_TEST_MODEL will not close the window in front, and ACTIVATE_DOCUMENT answered *"NOT activated"* when asked to bring the already-open elbow forward, so the owner closes the copy by hand. That close attempt ran once with the owner's elbow as its document - an Admin job run outside any transaction there, 1781 elements before and after, nothing changed. The owner's elbow file was never written.
