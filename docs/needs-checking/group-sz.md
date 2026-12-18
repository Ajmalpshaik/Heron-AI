# Needs checking — Group SZ

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group SZ - COPY_FILLED_REGION_TYPE version 1 copies a filled region type from an open project into the family in front - BUILT, NOT RUN IN REVIT (2026-12-15)

**Tracked as GitHub issue [#2014](https://github.com/Ajmalpshaik/Heron-AI/issues/2014) since 2026-12-15** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** Ajmal PS, on a QPDC fire-fighting family on Revit 2024 (2026-12-15), asked for the hatch in a 6 kg fire
extinguisher's plan symbol to become a solid fill. The family held **no filled region type at all**:
[`DRAW_FAMILY_FILLED_REGION`](../../brain/fragments/draw-family-filled-region/fragment.yaml) refused (*"No filled
region type is called ... It holds: none"*), and `DUPLICATE_TYPE` needs a type to start from. Revit's API has no
call that makes a filled region type; it can copy one between two open documents.
[`TRANSFER_PROJECT_STANDARDS`](../../brain/fragments/transfer-project-standards/fragment.yaml) already copies
filled region types that way, but only into a project - it refuses a family, and it is PROVEN, so it was not
widened. [`copy-filled-region-type`](../../brain/fragments/copy-filled-region-type/fragment.yaml) (new, DRAFT)
copies ONE named type - or, left out, "Solid Black" or the first type whose foreground is the solid fill - from
an open project into the family in front, optionally under a new name, refuses a name the family already has
before anything is copied, and reads the type back in the family. It compiles on Revit 2020 to 2027
(`tools/check-fragments-compile.py`, 2026-12-15). **Nothing here has been run in Revit.**

**Where:** any one release 2020 to 2027, Revit 2024 first (the owner's). **Scratch files only, never the
owner's family or a working model**, under `%TEMP%\heron-work\sz`:
- *Heron SZ Source.rvt* - a new project from the metric template, which holds "Solid Black" and "Diagonal Up".
  Open in Revit.
- *Heron SZ Empty.rfa* - a DISK COPY of a family that holds no filled region type at all - the 6 kg
  extinguisher's is the sure route. A new Generic Model with its filled region types deleted by hand would also
  do, but whether Revit lets the last one be deleted is not checked. Open, in front.

The cases are in the card's [`tests/cases.yaml`](../../brain/fragments/copy-filled-region-type/tests/cases.yaml).

| ID | Do this | Pass looks like |
|---|---|---|
| **SZ1** | **The copy, KEPT, then drawn with.** In *Heron SZ Empty*, `try-once` COPY_FILLED_REGION_TYPE, `sourceDocumentTitle` *Heron SZ Source*, `typeName` *Solid Black*. Then DRAW_FAMILY_FILLED_REGION, `regionType` *Solid Black*, a rectangle on *Ref. Level* (Revit 2023 and later) or in a 2D family's view | The type arrives and reads back *"Solid Black": foreground "<Solid fill>" (solid fill)*; the region is drawn and reads back solid; one entry in the family's undo list, none in the project's; *Heron SZ Source* unchanged |
| **SZ2** | **The proof legs, rolled back.** `typeName` left out, then `newName` *SZ Solid* | Left out: *"by default - "Solid Black", whose foreground is the solid fill"*. Renamed: reads back *"SZ Solid"* |
| **SZ3** | **The negatives, rolled back.** After SZ1: *Solid Black* again; `typeName` *No Such Type*; `sourceDocumentTitle` *Heron SZ*; the project in front; `newName` *SZ:Solid* | Each refused, nothing copied: the family's own *Solid Black* named with DRAW_FAMILY_FILLED_REGION and DUPLICATE_TYPE; the source's types listed; the open projects listed; TRANSFER_PROJECT_STANDARDS named, `notAFamily` true; the colon named |
| **SZ4** | **What came with it.** Read SZ1's `alsoCopied` and findings | Says whether a fill pattern arrived and whether Revit's Duplicate Types question was asked - the card's compatibility note does not know yet |
| **SZ5** | **Revit 2020** (D-131) | SZ1 to SZ3 answer the same, the drawing step in a 2D family's view (a 3D family's filled region arrived in 2023) |

**Promotion waits on SZ1 to SZ4.** SZ5 is wanted but does not hold it back. The owner signs (D-30); nobody else may.
