# Needs checking — Group TA

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group TA - REPORT_FAMILY_PARAMETER_USE version 1 says what uses each family parameter and which drive nothing - BUILT, NOT RUN IN REVIT (2026-12-18)

**Tracked as GitHub issue [#2018](https://github.com/Ajmalpshaik/Heron-AI/issues/2018) since 2026-12-18** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** [row 5b-2262](../fragment-issues/row-5b-2262.md). During family housekeeping on 2026-12-13 Ajmal PS asked
for "unused lines, unused parameters, everything", and no tool said which family parameters drive nothing: it was
worked out by hand from three reports, and a parameter labelling a dimension between reference planes
(*Overall_Right*) could not be seen at all. [`report-family-parameter-use`](../../brain/fragments/report-family-parameter-use/fragment.yaml)
(new, DRAFT, READ) lists every family parameter with what uses it - another parameter's formula, a dimension label
with the two ends it measures named, an array's count, a linked form, nested or connector field - follows formula
chains, and splits the ones that drive nothing into information only, Material parameters no form uses, and
probably leftover, by the parameter's kind, never by its name. It re-reads `DELETE_FAMILY_PARAMETERS`' own
detection. Compiles on Revit 2020 to 2027 (`tools/check-fragments-compile.py`, 2026-12-18).

**Where:** Revit 2024 first (owed LOCAL, Ajmal PS's PC). **A scratch copy, never a working family.**

**One job file for the proof legs:** [`tools/jobs/family-parameter-use-ta-2026-12-18.yaml`](../../tools/jobs/family-parameter-use-ta-2026-12-18.yaml).

| ID | Do this | Pass looks like |
|---|---|---|
| **TA0** | **Set up the copy, KEPT.** A disk copy of a family with two named reference planes and a solid extrusion, and a nested family and a connector (any duct or pipe accessory copy will do). Add and wire: *TA_Width* (Length) labelling a dimension between two named planes; *TA_Half* (Length) = *TA_Width* / 2, labelling nothing; *TA_Overall* (Length) = *TA_Width* + 100, labelling a dimension; *TA_Show* (Yes/No) on the extrusion's Visible; *TA_Body_Material* on its Material; the nested family's Length linked to *TA_Nested_Length*; the connector's Diameter or Width linked to *TA_Diameter*; and, labelling nothing, *TA_Spare_Material* (Material), *TA_Airflow* (Air Flow), *TA_Note* (Text), *TA_Spare_Len* (Length) | Each reads back in Family Types; save the copy |
| **TA1** | **The read, by name.** `revit_read` capability REPORT_FAMILY_PARAMETER_USE, nameContains *TA_* | *TA_Width*, *TA_Overall*, *TA_Show*, *TA_Body_Material*, *TA_Nested_Length*, *TA_Diameter* USED, each with its use; *TA_Width*'s line names both reference planes **by name**, the dimension's reading and *TA_Overall*'s formula; *TA_Half* and *TA_Spare_Len* in probablyLeftover; *TA_Spare_Material* in unusedMaterials with its finding; *TA_Airflow* and *TA_Note* in informationOnly; element count the same before and after |
| **TA2** | **The chain.** Add *TA_Chain* (Length) and set *TA_Half* = *TA_Chain* / 2; run TA1 again | *TA_Chain* in probablyLeftover, "read only by the formula of "TA_Half", which drive(s) nothing"; *TA_Width* still USED through its label |
| **TA3** | **The proof legs, rolled back.** The job file | Positive as TA1; negative (*ZZZ_Not_A_Parameter*) parameterCount 0, scanned non-zero |
| **TA4** | **Not a family.** With a project in front | notAFamily true and a finding saying so |
| **TA5** | **NOT ESTABLISHED, asked here:** a nested family instance whose **Label** (its type) is set to a Family Type parameter - is that parameter listed USED? It is read through `AssociatedParameters`, which has not been seen to carry it | Either USED with the nested family named, or DRIVES NOTHING - write down which; the second is a defect row |
| **TA6** | **Revit 2020** (D-131) | TA1 to TA4 answer the same; the kinds print as 2020 names them |
| **TA7** | **A type catalogue.** Save a *.txt* catalogue beside the copy naming *TA_Width* and run TA1 | typeCatalogue names the file and *TA_Width*, and *TA_Width*'s line says "set by the type catalogue" |

**Promotion waits on TA1 to TA4 and TA5's answer.** TA6 and TA7 are wanted but do not hold it back. The owner signs (D-30); nobody else may.
