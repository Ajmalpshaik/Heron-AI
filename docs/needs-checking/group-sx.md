# Needs checking — Group SX

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group SX - PLACE_FAMILY_INSTANCES version 10 nests a family on a reference line's own plane, and it turns with the line - PROVEN ON REVIT 2024 (2026-12-12), Revit 2020 owed

**Tracked as GitHub issue [#2010](https://github.com/Ajmalpshaik/Heron-AI/issues/2010) since 2026-12-12** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Struck 2026-12-27 from the records on this page (nothing was run again): SX0, SX1 and SX2.** Written by a
session with no Revit: the *Results* table below records each PASS on Revit 2024, on the scratch family *SX
Line Host*, and `place-family-instances` has not moved since. The other rows are as they were.

**Why:** [row 5b-2260](../fragment-issues/row-5b-2260.md). The threaded elbow's thread band and leg-2 single line
are nested parts that must sit on the planes of the reference line its Angle turns
([Group SW](group-sw.md)). [`place-family-instances`](../../brain/fragments/place-family-instances/fragment.yaml)
version 10 takes `workPlane` *"Reference Line <id> End"* (or Start, Flat, Upright), found as
`CREATE_FAMILY_FORMS` version 6 finds it, and hosts the Work Plane-Based family on that plane's reference. On
Flat or Upright the family's own X runs along the line. Each copy's facing, its X and its host are read back.
Compiles on Revit 2020, 2024 and 2025 (`tools/check-fragments-compile.py`, 2026-12-12).

**Where:** Revit 2024, session 9524. **Scratch families only, never the owner's elbow:** in
`%TEMP%\heron-work\sx`, a host *SX Line Host* (Metric Generic Model) and a part *SX Part* - Work Plane-Based,
Always Vertical off, a lopsided box 100 x 20 x 10 mm running from its origin along its own +X, so its facing and
its X can both be told apart.

| ID | Do this | Pass looks like |
|---|---|---|
| ~~**SX0**~~ | On the host, KEPT: *SX Angle* (Angle) = 90, *SX Length* (Length) = 200; CREATE_FAMILY_REFERENCE_LINE from the two centre planes, angle labelled *SX Angle*, length *SX Length*; LOAD_FAMILY *SX Part* | The line reads back with both labels; *SX Part* loaded **PASSED - matched 2026-12-27 (a session with no Revit) to the result recorded on this page; nothing was run again.** Recorded: Revit 2024, 2026-12-12, session 41540, scratch family `SX Line Host`. |
| ~~**SX1**~~ | **One copy KEPT on the End plane, then turned.** `try-once` PLACE_FAMILY_INSTANCES *SX Part* on *"Reference Line <id> End"* at the line's end point. REPORT_LOCATION on it; SET_FAMILY_TYPE_VALUES *SX Angle* 45, REPORT_LOCATION; *SX Angle* 90, REPORT_LOCATION | Placed 1, Revit naming the line as its host. At 45 its point is the line's end at 45 degrees (L cos 45, L sin 45 from the start) and its facing has turned by 45; back at 90 it reads as at first **PASSED - matched 2026-12-27 (a session with no Revit) to the result recorded on this page; nothing was run again.** Recorded: Revit 2024, 2026-12-12, session 41540, scratch family `SX Line Host`. |
| ~~**SX2**~~ | **The proof legs, rolled back.** Positive: on *"Reference Line <id> Flat"* at a point on the line. Negative: *"Reference Line <a reference plane's id> End"* | Positive: placed 1, its X along the line (the read-back's *"its X along"*). Negative: refused *"is not a reference line of this family"*, placed 0, nothing kept **PASSED - matched 2026-12-27 (a session with no Revit) to the result recorded on this page; nothing was run again.** Recorded: Revit 2024, 2026-12-12, session 41540, scratch family `SX Line Host`. |
| **SX3** | **Flat at another angle, rolled back:** SET_FAMILY_TYPE_VALUES *SX Angle* 45 as a setup step, then the SX2 positive at the turned line's point | Its X along the line at 45 degrees |
| **SX4** | **Revit 2020** (D-131) | SX1 to SX3 answer the same |

### Results, 2026-12-12 - Revit 2024, session 41540, scratch family `SX Line Host`

The rig, KEPT on the scratch files: *SX Part* made from Metric Generic Model, Work Plane-Based Yes and Always
Vertical No (read back), a solid box X 0 to 100, Y -10 to 10, Z 0 to 10 mm, saved. *SX Line Host* made from the same
template, *SX Angle* = 90 and *SX Length* = 200 in type *SX*, the reference line
`012260f5-2451-4195-83e9-ab3a12495101-00000b65` from 0,0 to 0,200 (start locked to both centre planes, angle from
*Center (Front/Back)* labelled *SX Angle*, length labelled *SX Length*), *SX Part* loaded (family id 2928), saved.

| ID | Result | What came back |
|---|---|---|
| SX0 | **PASS** | The line read back with both labels; *SX Part* loaded |
| SX1 | **PASS** | `try-once` on *"Reference Line ...b65 End"* at 0,200,0: placed 1 (id 3730), *"faces (0, 1, 0), its X along (1, 0, 0), hosted on the reference line ...b65"*. REPORT_LOCATION and REPORT_BOUNDING_BOX on 3730: at 90, AT (0, 200, 0), box 100 x 10 x 20 from (0, 200, -10); *SX Angle* 45, AT (141, 141, 0) - 200 cos 45 - box 78 x 78 x 20 from (141, 71, -10), the 100 x 10 part turned exactly 45 degrees; *SX Angle* 90, AT (0, 200, 0), box 100 x 10 x 20 again. REPORT_LOCATION's own *"turned"* (90, then 98.4) is Revit's Rotation about the model's Z and means nothing for a copy standing on an upright plane - the point and the box are the evidence |
| SX2 | **PASS** | [`tools/jobs/place-on-line-sx-2026-12-12.yaml`](../../tools/jobs/place-on-line-sx-2026-12-12.yaml), rolled back. Positive on *"... Flat"* at 0,100,0: placed 1, *"faces (0, 0, 1), its X along (0, 1, 0), hosted on the reference line"* - along the line. Negative *"Reference Line 2928 End"* (the part's family element): refused *"Nothing was placed. "2928" is not a reference line of this family"* |
| SX3 | **NOT RUN** | Left out: a part is placed while the angle is square, as the elbow's are; SX1 shows a placed copy turning with the line |
| SX4 | **NOT RUN** | Revit 2020 still owed (D-131) |

The scratch files stay saved in `%TEMP%\heron-work\sx` and open in Revit; the owner's elbow was not touched.

**PROVEN ON REVIT 2024 (2026-12-12):** Ajmal PS ran the accept line himself (fingerprint 13b5449f312b8bd0) and
raised the card to PROVEN with his own run of the promote line - his word: "Done, signed". Still owed: SX4, Revit
2020 (D-131).
