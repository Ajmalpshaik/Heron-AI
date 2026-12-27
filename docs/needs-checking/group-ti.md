# Needs checking — Group TI

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group TI - four fixes from the Victaulic coupling run: revit_change sends ACTIVATE_DOCUMENT to revit_show, FIT_MEP_JOINTS version 4 names the routing rule's part, SET_ROUTING_PREFERENCE version 4 warns of a part with no connectors, REPORT_ROUTING_PREFERENCES version 3 reads every type when nothing is selected - PARTLY RUN ON REVIT 2024 (2026-12-19 to 2026-12-21)

**Tracked as GitHub issue [#2039](https://github.com/Ajmalpshaik/Heron-AI/issues/2039) since 2026-12-18** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Written back 2026-12-27, read on the card files - nothing was run in Revit.** Today: `activate-document`
DRAFT, version 5; `fit-mep-joints` PROVEN, version 5; `set-routing-preference` DRAFT, version 4;
`report-routing-preferences` PROVEN, version 3. Where this page gives a card named here another status or
version, that was true when it was written. No check is struck by this: a card's proof is one recorded run,
and each row asks its own. A DRAFT is a label and not a gate since [D-249](../decisions/D-249.md), so no
chat refuses a card for being DRAFT.

**Struck 2026-12-27 from the records on this page (nothing was run again): TI6.** Written by a session with
no Revit: the *Results* table below records its PASS on Revit 2024, on a scratch copy of the fire fittings
routing test, and `report-routing-preferences` has not moved since. The other rows are as they were.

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
| ~~**TI1**~~ | **revit_change refuses ACTIVATE_DOCUMENT.** In a chat: `revit_change` `ACTIVATE_DOCUMENT` with the path of an open family. Then the same through `revit_show` | `revit_change`: REFUSED before anything is sent, naming OpenAndActivateDocument and revit_show (no job in the run log). `revit_show`: the family comes forward. (While ACTIVATE_DOCUMENT is DRAFT, revit_change refuses it as unproven first - that refusal names revit_show too.) |
| **TI2** | **SET_ROUTING_PREFERENCE warns, and keeps.** On the project's pipe type, `try-once` mode swap, group Unions, partName *Heron TI NoConnectors* (Family: Type). Then the same with *M_Coupling - Generic*, placed nowhere in the model first, so its count comes off a trial copy | First: the swap reads back as asked, and the SECOND finding is a WARNING - 0 pipe connector(s), a Unions part needs 2 - and the swap is kept. Second: no warning. Revit's Routing Preferences dialog shows each part |
| **TI3** | **FIT_MEP_JOINTS names the part.** With the Unions row on *Heron TI NoConnectors*, FIT_MEP_JOINTS on the two in-line pipes, as a dry run. Then with *M_Coupling - Generic* back in the row. Then with the Unions row emptied (SET_ROUTING_PREFERENCE mode remove) | First: refused, nothing kept, the message names the type's Unions rule 0 and *Heron TI NoConnectors* with 0 pipe connector(s), a union needs 2, and says Revit cannot insert such a part. Second: the union FITS. Third: says the type has NO Unions rule. No trial copy left in the model after any of them |
| **TI4** | **The trial copy.** In TI2 and TI3 the part is placed nowhere in the model first, so its connectors are read off a trial copy | Read the model's element count before and after each (COUNT_ELEMENTS on Pipe Fittings): unchanged after TI2's swap except the rule; TI3 rolled back whole. If a trial copy could not be placed, the message names the part's rule with no count - say which happened |
| **TI5** | **The tee's likely cause.** A tee family whose branch connector points up (+Z) in the Junctions row, FIT_MEP_JOINTS on the three pipes | If Revit builds it unjoined: the message names the branch not lying in plan and REPORT_FAMILY_CONNECTORS (row 5b-2234) |
| ~~**TI6**~~ | **REPORT_ROUTING_PREFERENCES with nothing selected.** Clear the selection, `revit_read` REPORT_ROUTING_PREFERENCES. Then with one pipe selected | First: runs (not *elements never supplied*), reports every pipe and duct type, and the first finding says nothing was handed in. Second: only that pipe's type, no such sentence **PASSED - matched 2026-12-27 (a session with no Revit) to the result recorded on this page; nothing was run again.** Recorded: Revit 2024, 2026-12-19, a scratch copy of the 2026-12-11 fire fittings routing test. |
| **TI7** | **A failure with a good part blames no part.** The scratch duct type's Elbows rule on a part placed nowhere in the model; two ducts whose drop is too short for that elbow; FIT_MEP_JOINTS as a dry run | Refused for the room, nothing kept; the message lists the Elbows rule(s) and their parts and adds NO connector blame and no tail - the part was counted off a trial copy (TI4) and has its 2 duct connectors. A false *0 connector(s)* here means the trial copy was counted before Revit listed its connectors |

**Promotion waits on TI2, TI3, TI4 and TI7 for the two PROVEN cards that went back to DRAFT, and on TI6 for
REPORT_ROUTING_PREFERENCES.** TI1 and TI5 are wanted but hold nothing back. The owner signs (D-30); nobody else may.

### Results, 2026-12-19 - Revit 2024 build 24.3.60.12, session 48708, add-in 0.5.0.0 (deployed 2026-12-04 - older than the add-in C# on main; see below), scratch disk copies under %TEMP%\heron-work only, every run rolled back unless said

| Row | Result |
|---|---|
| TI6 | **PASS** - scratch copy of the 2026-12-11 fire fittings routing test. Nothing selected (READ_SELECTION read 0 first): `readAll` true, `typesReported` 8, first finding *"8 pipe/duct type(s) reported - nothing was handed in, so every pipe and duct type in the model was read"*; SELECT_TYPES (PROVEN) reads the same 8 - 5 pipe types and Rectangular / Round / Oval Duct : Default. Negative in a family document: 0. Second half, the pipes of type *Standard* handed in: `typesReported` 1, `readAll` false, no such sentence; 18 fittings handed in: 0, each in `notRoutable` |
| TI1 to TI5, TI7 | NOT RUN - TI2 to TI4 need *Heron TI NoConnectors* (a pipe fitting with no connectors) and TI2 is a kept `try-once`; TI7 a scratch duct type |

REPORT_ROUTING_PREFERENCES set PROVEN at version 3, signed Ajmal PS (standing word). SET_ROUTING_PREFERENCE and FIT_MEP_JOINTS stay DRAFT.

### Run 2026-12-20 (evening), Revit 2024, the owner's real job model - NOT a proof; evidence for the owner to read (S6)

**What this is.** Ajmal PS ran FIT_MEP_JOINTS on his real job model *QPDC-MCC-HVAC-M3D_R00_ajmal.al* (Revit 2024 build
24.3.60.12, add-in 0.5.0.0 file 5d9ab12a362000b5) on the pipes the CREATE_MEP_RUNS run of the same minutes had drawn
([Group TH](group-th.md)). Source: Heron's run records on his PC (`heron_run_record`) and that day's add-in log. Job data
stays local: only the model name, ids and counts are written here. Predates D-248 (*save before unproven tools* was on).

| Item | His words | What the run record says |
|---|---|---|
| The kept run | `wf-20261220-150314-0232-b7c7`, 33 joints | **Same.** Kind `kept`, `fitted` 33, `jointCount` 33 among 33 runs, `failures` 0, `refused` none, `warnings` 0 |
| Mix | 12 elbows, 7 tees, 2 crosses, 12 reducers | **Same.** `elbows` 12, `tees` 7, `crosses` 2, `transitions` 12; `taps` 0, `unions` 0 |
| Onto heads | reducers straight onto sprinkler heads, d25 pipe on the 15 mm head connector | `ontoOutlets` 12, and the 12 `notMepCurve` ids are the heads (category Sprinklers, 12 modified). The d15 / d25 sizes are read from the neighbouring CREATE_MEP_RUNS record ("d15 and this is d25") - the fit record itself does not print the head's size |
| Before it | - | The same 45 elements were first run rolled back (`wf-20261220-150306-0230-bdf5`, identical counts), then kept 8 seconds later |
| **What he did not mention** | - | The kept run **deleted 110 elements** (271 counted: 78 added, 83 modified, 110 deleted); the add-in's line says the delete box was off and Ctrl+Z brings back all of it as one step. The record gives ids only, no names. Likely Revit's own piping systems merged as the fittings joined the pipes (the card does not read them in this version) - **NOT CONFIRMED**. A *sync with central* is logged 43 seconds after the kept run (15:03:59 UTC), by the user's own action, not Heron's |

**The negative case: NOT FOUND ON THIS PC.** He reports a d50 drop of 147 mm into a d100 main, refused by Revit with
*"pipe modified to be in the opposite direction"* on element 1551181, the whole job rolled back. **There is no run record
for it** (Heron writes none for a failed job) and **the add-in log does not carry Revit's words.** What the PC does show:
a `fit-mep-joints` job ended at 15:02:51 UTC with no "kept" line in the undo guard, which fits a rollback but does not
say why; element 1551181 is a d50 pipe drawn by the CREATE_MEP_RUNS run (record `wf-20261220-150137-0226-1e42`); and at
15:04:22 a 147 mm **d40** pipe was drawn and kept between that d50 pipe and the d100 main (`wf-20261220-150422-0235-d07c`),
after a rolled-back SET_MEP_SIZE on 1551181 to d40 (`wf-20261220-150413-0234-8163`, `notApplicable` 1551181). So the 147 mm
piece in the record is d40, not d50. Written here as the owner's report, **record not found**.

**The code that ran was older than the card.** The answer has no `tapNotes` (added in version 5, commit 9448e7e87,
13:47 local the same day), so the fragment that ran was version 4 or older; the card is now version 5. Same rule as Group TH.

**Why the card stays DRAFT in this change.** A kept production run is not a validate record; the negative case has no
record; and the code run is not the code on the card (D-30 stale rule). Stamping a version 5 proof from it would be false.
Group TI's TI2, TI3, TI4 and TI7 are also still owed for this card (version 4's change).

**Owed, LOCAL, Revit 2024 (his word on record: "make it proven"):** deploy the current add-in and brain; run
`heron_bridge_client.py validate fit-mep-joints` (its write and tracking options are in that file's header; the inputs are in the card's `tests/cases.yaml`) (rolls back) including the too-short-drop case so Revit's
refusal is in the record; `python brain/heron_validate.py draft fit-mep-joints --from <record>`; `accept fit-mep-joints
--by "Ajmal PS"`.

### Run 2026-12-21 - validate, Revit 2024 build 24.3.60.12, session 49052, add-in 0.5.0.0 (file b2caea9084635fc8), cards from main `dbff9e337`, scratch project `%TEMP%\heron-work\tests-1220\Scratch Project.rvt` (Systems-Default_Metric), never saved. Every test leg rolled back; setup kept in the scratch only.

`validate fit-mep-joints --write --setup create-mep-runs --keep-chain`: positive, a 300x300 corner (0,20000 -> 4000,20000 -> 4000,24000 at z 3000) -> fitted 1, one elbow, 2 free ends, refused null. Negative, one straight run -> fitted 0, refused "one run was given and neither of its ends meets anything". Draft made (gap: no second route). **Waits for the owner's accept.**
**Too-short drop - RECORDED 2026-12-21 (corrected).** The same setup with a 100 mm drop (4000,40000,3000 -> 4000,40000,2900): Revit refused it - "The duct/pipe has been modified to be in the opposite direction causing the connections to be invalid." (1 element) - and Heron rolled the whole job back with that sentence (`operation_failed`), in seconds. An earlier note here said the run hung 10+ minutes: **that was wrong.** The add-in log shows the job ended at 09:56:18Z; what waited was `validate`'s own "press Enter" prompt for a negative leg nobody gave, in a shell with no keyboard. Fixed in the client the same day (`_prompt` raises EOFError when standard input is not a terminal; tests/test_prompt_no_keyboard.py).

### Run on Revit 2024, 2026-12-27

Cards from main `dba1e2284`, on a new scratch model that was not saved as proof of anything; not workshared. Run by the session that had Revit open and
reported to the one that wrote this page, which had none. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| TI1 | **PASS.** `revit_change` refused ACTIVATE_DOCUMENT before anything was sent and named `revit_show`; `revit_show` brought the file to the front | - |

Nothing here signs or promotes anything.
