# Needs checking — Group TI

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group TI - four fixes from the Victaulic coupling run: revit_change sends ACTIVATE_DOCUMENT to revit_show, FIT_MEP_JOINTS version 4 names the routing rule's part, SET_ROUTING_PREFERENCE version 4 warns of a part with no connectors, REPORT_ROUTING_PREFERENCES version 3 reads every type when nothing is selected - BUILT, NOT RUN IN REVIT (2026-12-18)

**Tracked as GitHub issue [#2039](https://github.com/Ajmalpshaik/Heron-AI/issues/2039) since 2026-12-18** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** a live run on Revit 2024 on 2026-12-10 (Heron session 48396), testing a grooved coupling family nested
in a pipe elbow family in a scratch project made by `CREATE_FAMILY_DOCUMENT` from Mechanical-Default_Metric.rte,
found five things (rows [5b-2269](../fragment-issues/row-5b-2269.md) to [5b-2273](../fragment-issues/row-5b-2273.md),
issues #2005 and #1994). Four are changed here; the fifth, ACTIVATE_DOCUMENT not naming an open document that has
no file (row 5b-2270), is the work of the branch fixing row 5b-2281 and is not changed here. Everything compiles
on Revit 2020 to 2027 (`tools/check-fragments-compile.py`, 2026-12-18) and the server's rule is held by
`tests/test_read_door.py` section 13b. **Nothing here has been run in Revit.** FIT_MEP_JOINTS and
SET_ROUTING_PREFERENCE were PROVEN and are DRAFT again because their C# moved (D-30); until this group is signed,
`revit_change` refuses them and a chat runs them once with `try-once`.

**Where:** Revit 2024, the owner's. **Scratch files only - never a working model**, under `%TEMP%\heron-work\ti`:
- *Heron TI Pipes.rvt* - a new project from Mechanical-Default_Metric.rte, with two straight pipes in line, the
  same size, their ends meeting (a union joint), and three pipes meeting at a point (a tee joint).
- *Heron TI NoConnectors.rfa* - a DISK COPY of M_Coupling - Generic with both connectors deleted, loaded into the
  project. (The 2026-12-10 family, an elbow nesting the Victaulic coupling, also did, if a copy is to hand.)

The cases are in each card's `tests/cases.yaml`.

| ID | Do this | Pass looks like |
|---|---|---|
| **TI1** | **revit_change refuses ACTIVATE_DOCUMENT.** In a chat: `revit_change` `ACTIVATE_DOCUMENT` with the path of an open family. Then the same through `revit_show` | `revit_change`: REFUSED before anything is sent, naming OpenAndActivateDocument and revit_show (no job in the run log). `revit_show`: the family comes forward. (While ACTIVATE_DOCUMENT is DRAFT, revit_change refuses it as unproven first - that refusal names revit_show too.) |
| **TI2** | **SET_ROUTING_PREFERENCE warns, and keeps.** On the project's pipe type, `try-once` mode swap, group Unions, partName *Heron TI NoConnectors* (Family: Type). Then the same with *M_Coupling - Generic*, placed nowhere in the model first, so its count comes off a trial copy | First: the swap reads back as asked, and the SECOND finding is a WARNING - 0 pipe connector(s), a Unions part needs 2 - and the swap is kept. Second: no warning. Revit's Routing Preferences dialog shows each part |
| **TI3** | **FIT_MEP_JOINTS names the part.** With the Unions row on *Heron TI NoConnectors*, FIT_MEP_JOINTS on the two in-line pipes, as a dry run. Then with *M_Coupling - Generic* back in the row. Then with the Unions row emptied (SET_ROUTING_PREFERENCE mode remove) | First: refused, nothing kept, the message names the type's Unions rule 0 and *Heron TI NoConnectors* with 0 pipe connector(s), a union needs 2, and says Revit cannot insert such a part. Second: the union FITS. Third: says the type has NO Unions rule. No trial copy left in the model after any of them |
| **TI4** | **The trial copy.** In TI2 and TI3 the part is placed nowhere in the model first, so its connectors are read off a trial copy | Read the model's element count before and after each (COUNT_ELEMENTS on Pipe Fittings): unchanged after TI2's swap except the rule; TI3 rolled back whole. If a trial copy could not be placed, the message names the part's rule with no count - say which happened |
| **TI5** | **The tee's likely cause.** A tee family whose branch connector points up (+Z) in the Junctions row, FIT_MEP_JOINTS on the three pipes | If Revit builds it unjoined: the message names the branch not lying in plan and REPORT_FAMILY_CONNECTORS (row 5b-2234) |
| **TI6** | **REPORT_ROUTING_PREFERENCES with nothing selected.** Clear the selection, `revit_read` REPORT_ROUTING_PREFERENCES. Then with one pipe selected | First: runs (not *elements never supplied*), reports every pipe and duct type, and the first finding says nothing was handed in. Second: only that pipe's type, no such sentence |
| **TI7** | **A failure with a good part blames no part.** The scratch duct type's Elbows rule on a part placed nowhere in the model; two ducts whose drop is too short for that elbow; FIT_MEP_JOINTS as a dry run | Refused for the room, nothing kept; the message lists the Elbows rule(s) and their parts and adds NO connector blame and no tail - the part was counted off a trial copy (TI4) and has its 2 duct connectors. A false *0 connector(s)* here means the trial copy was counted before Revit listed its connectors |

**Promotion waits on TI2, TI3, TI4 and TI7 for the two PROVEN cards that went back to DRAFT, and on TI6 for
REPORT_ROUTING_PREFERENCES.** TI1 and TI5 are wanted but hold nothing back. The owner signs (D-30); nobody else may.

### Results, 2026-12-19 - Revit 2024 build 24.3.60.12, session 48708, add-in 0.5.0.0 (deployed 2026-12-04 - older than the add-in C# on main; see below), scratch disk copies under %TEMP%\heron-work only, every run rolled back unless said

| Row | Result |
|---|---|
| TI6 | **PASS** - scratch copy of the 2026-12-11 fire fittings routing test. Nothing selected (READ_SELECTION read 0 first): `readAll` true, `typesReported` 8, first finding *"8 pipe/duct type(s) reported - nothing was handed in, so every pipe and duct type in the model was read"*; SELECT_TYPES (PROVEN) reads the same 8 - 5 pipe types and Rectangular / Round / Oval Duct : Default. Negative in a family document: 0. Second half, the pipes of type *Standard* handed in: `typesReported` 1, `readAll` false, no such sentence; 18 fittings handed in: 0, each in `notRoutable` |
| TI1 to TI5, TI7 | NOT RUN - TI2 to TI4 need *Heron TI NoConnectors* (a pipe fitting with no connectors) and TI2 is a kept `try-once`; TI7 a scratch duct type |

REPORT_ROUTING_PREFERENCES set PROVEN at version 3, signed Ajmal PS (standing word). SET_ROUTING_PREFERENCE and FIT_MEP_JOINTS stay DRAFT.
