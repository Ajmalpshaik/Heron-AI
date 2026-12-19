# Needs checking — Group TJ

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group TJ - REPORT_FAMILY_PARAMETER_USE version 1 says what uses each family parameter and which drive nothing - BUILT, NOT RUN IN REVIT (2026-12-18)

**Tracked as GitHub issue [#2018](https://github.com/Ajmalpshaik/Heron-AI/issues/2018) since 2026-12-18** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** [row 5b-2290](../fragment-issues/row-5b-2290.md). During family housekeeping on 2026-12-13 Ajmal PS asked
for "unused lines, unused parameters, everything", and no tool said which family parameters drive nothing: it was
worked out by hand from three reports, and a parameter labelling a dimension between reference planes
(*Overall_Right*) could not be seen at all. [`report-family-parameter-use`](../../brain/fragments/report-family-parameter-use/fragment.yaml)
(new, DRAFT, READ) lists every family parameter with what uses it - another parameter's formula, a dimension label
with the two ends it measures named, an array's count, a linked form, nested or connector field - follows formula
chains, and splits the ones that drive nothing into information only, Material parameters no form uses, and
probably leftover, by the parameter's kind, never by its name. It re-reads `DELETE_FAMILY_PARAMETERS`' own
detection. Compiles on Revit 2020 to 2027 (`tools/check-fragments-compile.py`, 2026-12-18).

**Where:** Revit 2024 first (owed LOCAL, Ajmal PS's PC). **A scratch copy, never a working family.**

**One job file for the proof legs:** [`tools/jobs/family-parameter-use-tj-2026-12-18.yaml`](../../tools/jobs/family-parameter-use-tj-2026-12-18.yaml).

| ID | Do this | Pass looks like |
|---|---|---|
| **TJ0** | **Set up the copy, KEPT.** A disk copy of a family with two named reference planes and a solid extrusion, and a nested family and a connector (any duct or pipe accessory copy will do). Add and wire: *TJ_Width* (Length) labelling a dimension between two named planes; *TJ_Half* (Length) = *TJ_Width* / 2, labelling nothing; *TJ_Overall* (Length) = *TJ_Width* + 100, labelling a dimension; *TJ_Show* (Yes/No) on the extrusion's Visible; *TJ_Body_Material* on its Material; the nested family's Length linked to *TJ_Nested_Length*; the connector's Diameter or Width linked to *TJ_Diameter*; and, labelling nothing, *TJ_Spare_Material* (Material), *TJ_Airflow* (Air Flow), *TJ_Note* (Text), *TJ_Spare_Len* (Length), and two SHARED ones from any shared parameter file, *TJ_Shared_Material* (Material) and *TJ_Shared_Len* (Length); *TJ_Duct_Size* (Duct Size) labelling nothing; *TJ_Count* (Integer) as the count of an array; *TJ_Velocity* (Length) read only by a SHARED Air Flow *TJ_Shared_Flow* = *TJ_Velocity* * 1. Heron sets these up: ADD_FAMILY_PARAMETERS and ADD_FAMILY_SHARED_PARAMETERS, SET_FAMILY_FORMULA, LABEL_FAMILY_DIMENSION, LINK_FAMILY_PARAMETER - or start from a scratch copy of a family that already has a label, a formula, a nested link and a connector link | Each reads back in Family Types; save the copy |
| **TJ1** | **The read, by name.** `revit_read` capability REPORT_FAMILY_PARAMETER_USE, nameContains *TJ_* | *TJ_Width*, *TJ_Overall*, *TJ_Show*, *TJ_Body_Material*, *TJ_Nested_Length*, *TJ_Diameter* USED, each with its use; *TJ_Width*'s line names both reference planes **by name**, the dimension's reading and *TJ_Overall*'s formula; *TJ_Half* and *TJ_Spare_Len* in probablyLeftover; *TJ_Spare_Material* in unusedMaterials with its finding; *TJ_Airflow* and *TJ_Note* in informationOnly; *TJ_Shared_Material* in unusedMaterials (shared does not hide it); *TJ_Shared_Len* in informationOnly as "a shared Length"; *TJ_Duct_Size* in probablyLeftover; *TJ_Count* USED by its array; *TJ_Velocity* in informationOnly, feeding *TJ_Shared_Flow*; element count the same before and after |
| **TJ2** | **The chain.** Add *TJ_Chain* (Length) and set *TJ_Half* = *TJ_Chain* / 2; run TJ1 again | *TJ_Chain* in probablyLeftover, "read only by the formula of "TJ_Half", which drive(s) nothing"; *TJ_Width* still USED through its label |
| **TJ3** | **The proof legs, rolled back.** The job file | Positive as TJ1; negative (*ZZZ_Not_A_Parameter*) parameterCount 0, scanned non-zero |
| **TJ4** | **Not a family.** With a project in front | notAFamily true and a finding saying so |
| **TJ5** | **NOT ESTABLISHED, asked here:** a nested family instance whose **Label** (its type) is set to a Family Type parameter - is that parameter listed USED? It is read through `AssociatedParameters`, which has not been seen to carry it | Either USED with the nested family named, or DRIVES NOTHING - write down which; the second is a defect row |
| **TJ6** | **Revit 2020** (D-131) | TJ1 to TJ4 answer the same; the kinds print as 2020 names them; *TJ_Duct_Size* still in probablyLeftover (2020 calls the kind HVACDuctSize) |
| **TJ7** | **A type catalogue.** Save a *.txt* catalogue beside the copy naming *TJ_Width* and run TJ1 | typeCatalogue names the file and *TJ_Width*, and *TJ_Width*'s line says "set by the type catalogue" |

**Promotion waits on TJ1 to TJ4 and TJ5's answer.** TJ6 and TJ7 are wanted but do not hold it back. The owner signs (D-30); nobody else may.

### Results, 2026-12-19 - Revit 2024 build 24.3.60.12, session 48708, add-in 0.5.0.0 (deployed 2026-12-04 - older than the add-in C# on main; see below), scratch disk copies under %TEMP%\heron-work only, every run rolled back unless said

| Row | Result |
|---|---|
| TJ3 | **PASS** - on a disk copy of a QPDC flow bar family (*Heron TJ FlowBar Copy*), `nameContains` *Plenum_*: `parameterCount` 8, Plenum_Length / Plenum_Lift / Plenum_Mouth_Height USED by the nested plenum's Length / Elevation from Level / Face_Height; *ZZZ_Not_A_Parameter*: 0 |
| TJ0 to TJ2, TJ4 to TJ7 | NOT RUN - TJ0 is a kept setup |

REPORT_FAMILY_PARAMETER_USE stays DRAFT.
