# Needs checking — Group TB

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group TB - EDIT_TEXT_VALUES version 11 renames a TAG's family through field Family - PARTLY RUN ON REVIT 2024 (2026-12-19 and 2026-12-27)

**Tracked as GitHub issue [#2017](https://github.com/Ajmalpshaik/Heron-AI/issues/2017) since 2026-12-18**, with its
row - the checks still owed are listed here; tick them in that issue when they are done. Every result stays in this file.

**Written back 2026-12-27, read on the card files - nothing was run in Revit.** Today: `edit-text-values`
DRAFT, version 13. Where this page gives a card named here another status or version, that was true when it
was written. No check is struck by this: a card's proof is one recorded run, and each row asks its own.

**Why:** [row 5b-2268](../fragment-issues/row-5b-2268.md). On a real QPDC job (Revit 2024, 2026-12-03) 15 Mechanical
Equipment Tags were handed to [`EDIT_TEXT_VALUES`](../../brain/fragments/edit-text-values/fragment.yaml) with field
Family, and version 10 refused them as *"nothing handed in belongs to a loaded family"*, blaming system families. A
tag is neither a `Family`, a `FamilySymbol` nor a `FamilyInstance`, so version 10 never looked at its type. Version
11 reads the type of anything else handed in, and a type that is a loaded family's symbol gives that family. The
refusal says "system family" only when the type really is a system type. It compiles on Revit 2020 to 2027
(`tools/check-fragments-compile.py`, 2026-12-18). **What ran in Revit since is in the results
below.**

**Where:** Revit 2024 first (the owner's), LOCAL on his PC. **A scratch copy only, never the QPDC model or any
working model**: a disk copy of a Revit 2024 sample project (`rac_basic_sample_project.rvt` has door tags and room
tags) under `%TEMP%\heron-work\tb`, called *Heron TB Scratch.rvt*. Every run rolled back unless the row says KEPT.

The cases are in the card's [`tests/cases.yaml`](../../brain/fragments/edit-text-values/tests/cases.yaml), under
VERSION 11.

| ID | Do this | Pass looks like |
|---|---|---|
| **TB1** | **A tag's family renamed - the positive case.** Select two or more door tags of ONE tag family in a plan. Field Family, mode prefix, text "TB_" | `changed` holds the tag FAMILY's id, `familyRename` *"'<old>' is now 'TB_<old>'. Its N type(s) and EVERY instance ..."*, `absent` 0. LOOKED AT: the Project Browser's Annotation Symbols / Door Tags shows the new name; the tags on the view still show |
| **TB2** | **Room tags too.** The same with two room tags (a room tag is not an `IndependentTag`; its type is still a loaded family's) | As TB1, with the room tag family renamed |
| **TB3** | **A wall is still refused - the negative case.** Select two walls. Field Family, mode set, text "TB Wall" | REFUSED, NOTHING WAS RENAMED, the reason naming 2 element(s) of a **system family's** type, and field Name for their type names. No family renamed. Then two reference planes, same values: refused *"2 with no type at all"*, no system family named |
| ~~**TB4**~~ | **A plain family instance still works - no regression.** One door (a `FamilyInstance`). Field Family, mode prefix, text "TB_" | The door's family renamed, as version 10 did |
| ~~**TB5**~~ | **Two different tag families - still refused.** A door tag and a room tag together, field Family, mode set | REFUSED *"covers 2 different families"*, both named, nothing renamed |
| ~~**TB7**~~ | **The answer that moved.** Two doors and their two door tags together (a window selection), field Family, mode prefix | REFUSED *"covers 2 different families"*, the door family and the door tag family named, nothing renamed. Version 10 renamed the door family here and set the tags aside |
| **TB6** | **Revit 2020** (D-131) | TB1, TB3 and TB4 answer the same |

**Promotion waits on TB1, TB3 and TB4.** TB2, TB5, TB6 and TB7 are wanted but do not hold it back. The owner signs
(D-30); nobody else may.

### Results, 2026-12-19 - Revit 2024 build 24.3.60.12, session 48708, add-in 0.5.0.0 (deployed 2026-12-04 - older than the add-in C# on main; see below), scratch disk copies under %TEMP%\heron-work only, every run rolled back unless said

| Row | Result |
|---|---|
| TB1 | **PASS** - 31 door tags in *03 - Floor* of a scratch copy of rac_basic_sample_project: `changed` [87880], *"'M_Door Tag' is now 'TB_M_Door Tag'. Its 1 type(s) and EVERY instance ..."*, `absent` 0. Rolled back, so the Project Browser look was not taken - Ajmal PS to spot-check |
| TB3 | **PASS** - walls, mode set, text "TB Wall": *"nothing handed in belongs to a loaded family, so NOTHING WAS RENAMED - 64 of a system family's type ... field Name's"*. Second half, 6 reference planes: *"NOTHING WAS RENAMED - 6 with no type at all"* |
| TB4 | **PASS** - the one door of M_Double-Glass 1 (prefix TB_): *"'M_Double-Glass 1' is now 'TB_M_Double-Glass 1'. Its 5 type(s) ..."* |
| TB2, TB5, TB6, TB7 | NOT RUN |

Signed proof: job `tools/jobs/draft-proving-2026-12-19.yaml` (TB1 + TB3). EDIT_TEXT_VALUES set PROVEN at version 11, signed Ajmal PS under his standing word (2026-12-03, "sign it"; 2026-12-19 spoken: "that you can make it proven").

### Run on Revit 2024, 2026-12-27

Cards from main `dba1e2284`, on a new scratch model that was not saved as proof of anything; not workshared. Run by the session that had Revit open and
reported to the one that wrote this page, which had none. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| TB1 | **Part, PASS** | the Project Browser |
| TB2 | **Part, PASS** | the Project Browser |
| TB3 | **Part, PASS**, the walls | the reference planes on this version; they passed on version 11 |
| TB4 | **PASS** | - |
| TB5 | **PASS** | - |
| TB7 | **PASS** | - |

TB6 needs Revit 2020 and did not run.

Nothing here signs or promotes anything.
