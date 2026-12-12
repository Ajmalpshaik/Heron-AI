# Needs checking — Group SX

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group SX - PLACE_FAMILY_INSTANCES version 10 nests a family on a reference line's own plane, and it turns with the line - DRAFT, run owed on Revit 2024 and 2020

**Tracked as GitHub issue [#2010](https://github.com/Ajmalpshaik/Heron-AI/issues/2010) since 2026-12-12** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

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
| **SX0** | On the host, KEPT: *SX Angle* (Angle) = 90, *SX Length* (Length) = 200; CREATE_FAMILY_REFERENCE_LINE from the two centre planes, angle labelled *SX Angle*, length *SX Length*; LOAD_FAMILY *SX Part* | The line reads back with both labels; *SX Part* loaded |
| **SX1** | **One copy KEPT on the End plane, then turned.** `try-once` PLACE_FAMILY_INSTANCES *SX Part* on *"Reference Line <id> End"* at the line's end point. REPORT_LOCATION on it; SET_FAMILY_TYPE_VALUES *SX Angle* 45, REPORT_LOCATION; *SX Angle* 90, REPORT_LOCATION | Placed 1, Revit naming the line as its host. At 45 its point is the line's end at 45 degrees (L cos 45, L sin 45 from the start) and its facing has turned by 45; back at 90 it reads as at first |
| **SX2** | **The proof legs, rolled back.** Positive: on *"Reference Line <id> Flat"* at a point on the line. Negative: *"Reference Line <a reference plane's id> End"* | Positive: placed 1, its X along the line (the read-back's *"its X along"*). Negative: refused *"is not a reference line of this family"*, placed 0, nothing kept |
| **SX3** | **Flat at another angle, rolled back:** SET_FAMILY_TYPE_VALUES *SX Angle* 45 as a setup step, then the SX2 positive at the turned line's point | Its X along the line at 45 degrees |
| **SX4** | **Revit 2020** (D-131) | SX1 to SX3 answer the same |
