# Needs checking — Group OX

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone. **The
> register's rules, and every group's place in it, are on that page.** A new row for this group goes in
> this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads it back
> into the register for every tool that reads it, so a row here is seen exactly as it was seen there.

## Group OX - a job that works only outside the model opens no transaction group in it (D-192): a new family from a chat, and an export of families - BUILT 2026-11-20; OX1 and OX2's positive RUN ON REVIT 2024 2026-11-21, OX2's negative and OX3 to OX5 owed

**Tracked as GitHub issue [#1142](https://github.com/Ajmalpshaik/Heron-AI/issues/1142) since 2026-11-20** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** [D-192](../decisions/D-192.md), for issues [#1121](https://github.com/Ajmalpshaik/Heron-AI/issues/1121)
(row 5b-1912: a new family opened a write in the pinned project) and
[#941](https://github.com/Ajmalpshaik/Heron-AI/issues/941) (rows 21, 5b-1407 and 5b-1411: Revit refused
`EditFamily` inside Heron's group). A card that declares `noGroupOpen` runs, as an Admin or a Publish job,
with no `TransactionGroup` in the model it is aimed at, measured before and after. Built in a cloud container
with no Revit: it compiles for every release (`tools/check-compile.py`, the .NET 10 SDK), the dialog sentence
runs in `tests/Heron.DialogNote.TestHost`, and `tests/test_outside_the_model.py` reads the rest as text -
**none of it has met a Revit**. Rebuild the add-in and restart Revit first (`python tools/heron-ready.py`):
an add-in built before this refuses both cards (`needs_unbound`), and nothing is changed by that.

| Change | Files | Row | Checks |
|---|---|---|---|
| A new family opens no group in the pinned project, and opens in a window in one call | `RevitFragment.cs`, `create-family-document/fragment.yaml` (version 4) | [5b-1912](../fragment-issues/row-5b-1912.md) | OX1, OX2 |
| Export families reaches `EditFamily` | `RevitFragment.cs`, `export-families/fragment.yaml` (version 2) | [21](../fragment-issues/section-5-rows-001-025.md), [5b-1407, 5b-1411](../fragment-issues/section-5b-rows-1401-1425.md) | OX3, OX4 |
| The refusals and the words | `RevitFragment.cs`, `HeronDialogNote.cs`, `heron_bridge_client.py` | - | OX5 |

**The models: scratch copies, never a working model.** For OX1 and OX2 a scratch copy of a sample project
in `%TEMP%\heron-work\ox`, pinned in the chat; for OX3 and OX4 the scratch copies of rows 5b-1407 and 5b-1411 -
`P1102 MEP` (Revit 2020's `rme_advanced_sample_project.rvt`) and `Snowdon Towers Sample Structural` (Revit
2024) - with an empty folder `%TEMP%\heron-work\ox\families` to export into. Admin on for OX1 and OX2,
Publish on for OX3 and OX4; read the document name on every reply.

**Matched to the recorded proofs, 2026-12-03 (session R5, a cloud session with no Revit; issue #1142).** Each item below was read against its card as `main` (e6d56b1) holds it, and is struck only where a recorded run did the item's own case - positive and negative - or where the item says it is answered another way. Nothing was run on a model; no card, no proof and no signature was changed. Struck before this reading: OX3. OX1 has a recorded run on Revit 2024 and misses only a look at the Activity pane. All other items stay owed.

| ID | Do this | Pass looks like |
|---|---|---|
| **OX1** | *A new family with a project pinned and in front, positive* - pin the chat to the scratch project; `revit_change CREATE_FAMILY_DOCUMENT` with `templatePath` Metric Generic Model and `savePath` `%TEMP%\heron-work\ox\OxFam1.rfa`; then Revit's Undo list in the project | The family opens in a window **in this one call** (no *"IS SAVED, NOT YET IN A WINDOW"*); the reply's verdict says *"RAN OUTSIDE THE MODEL"*, `ranOutsideTheModel` true, `elementsCounted` the project's count, and `outcome: KEPT`; the project's Undo list has **no** *Heron: create-family-document* entry and the project is not marked changed. On Heron's Activity pane the row reads *Kept*; if an Undo button stands beside it, pressing it is refused (*undo_refused* - it is not Heron's last change there) and nothing is undone - write down which. **Negative:** `savePath` an existing file - refused by the card, no family made, no window, the project unchanged **Proof read 2026-12-03 (R5, a cloud session, no Revit) - STILL OWED - one look left.** The 2026-11-21 run above (Revit 2024, *Project1*) ran the positive and the negative: `outcome: KEPT`, `noGroupOpen` true, the family in a window in one call, Project1's Undo list looked at and empty; the second call refused *already exists*. What is not done is the Activity pane's *Kept* row and whether an Undo button stands beside it (the run says "not looked at"). Not struck: that part is part of the pass. `create-family-document` is PROVEN at version 4 (proof 2026-11-02, Revit 2020, a family template). |
| **OX2** | *The same with a different model in front* - pinned to the scratch project, a second scratch model in front | As OX1: one call, a window, no Undo entry in either model. **Negative:** an add-in built before 2026-11-20 - write down that it answers `needs_unbound` naming `noGroupOpen`, and that nothing was made **Proof read 2026-12-03 (R5, a cloud session, no Revit) - STILL OWED.** The positive ran on Revit 2024 on 2026-11-21 (see the run above); the negative - an add-in built before 2026-11-20 - was not run, and cannot be arranged on a PC that only has today's add-in. Say that, and the check is closed with the negative marked not arrangeable. |
| ~~**OX3**~~ | *Export families on Revit 2020, positive* - row 5b-1407 again on `P1102 MEP`: `EXPORT_FAMILIES` with `nameContains` `M_Rectangular Elbow` and the empty folder, through `validate --write --allow-publish` (a proving run, sent as `run_fragment_publish`, no apply) | `saved` 2, two `.rfa` files in the folder, `refused` empty - not *"Revit refused to open it for editing"*; the verdict *"A ROLLBACK CANNOT TAKE ALL OF THIS BACK ... no transaction group open"*, `outsideStands` true; the proof draft says *"run with NO transaction group open"*; the project unchanged (count, not marked changed). **Negative:** `nameContains ZZZNOTHINGHERE` - `saved` 0, nothing written |
| **OX4** | *Export families on Revit 2024* - row 5b-1411 again on `Snowdon Towers Sample Structural`, `nameContains` `Concrete-Rectangular-Column` | `saved` 1, the file in the folder, the project unchanged. **Negative:** as OX3's **Proof read 2026-12-03 (R5, a cloud session, no Revit) - STILL OWED.** `export-families` is PROVEN at version 2 on Revit 2020 only (proof 2026-11-26, *P1102 MEP*, OX3's run); nothing is on record for Revit 2024 and *Snowdon Towers Sample Structural*. |
| **OX5** | *The refusals* - a scratch card that declares `noGroupOpen` and is `risk: MODIFY`, sent through `revit_change`; then one that declares it beside `editScopeFailures` as ADMIN | Each `bad_contract`, *"Nothing was run; the card needs correcting"*, the model unchanged. **Negative:** OX1's card - runs **Proof read 2026-12-03 (R5, a cloud session, no Revit) - STILL OWED.** No run on record; the refusals are the add-in's, so no card proof answers them. |
| **OX6** | *A new PROJECT from a project template, saved as a `.rvt`, under this card's own name - Revit 2020, with a negative* ([row 5b-2087](../fragment-issues/row-5b-2087.md): `CREATE_FAMILY_DOCUMENT`'s 2026-11-02 proof ran a FAMILY template; the project route was run and signed on 2026-10-20 as `CREATE_PROJECT_DOCUMENT` ([Group CM](group-cm.md) CM6, Revit 2020) before that card was merged in at version 3, and since then has only been used as an arranging step - Groups NG, NK0, NR, NY, MI1, OC0, OD0, OE1 and OH0 on Revit 2024 and 2020, and the 2026-11-21 line of OX2 above, none with a negative or a signature under this card). Revit 2020, a scratch project pinned in the chat and a second document in front, Admin on: `revit_change CREATE_FAMILY_DOCUMENT` with `templatePath` Revit 2020's own `DefaultMetric.rte` (Options, File Locations names its folder) and `savePath` `%TEMP%\heron-work\ox\OxProj1.rvt`; then the pinned project's Undo list | `outcome: KEPT`, `noGroupOpen` true and the verdict *"RAN OUTSIDE THE MODEL"* with the pinned project's element count the same before and after; **`OxProj1.rvt` exists in the folder** and opens as a project (not a family) in this one call; the pinned project has **no** *Heron: create-family-document* entry in its Undo list and is not marked changed. **Negative:** a `templatePath` naming a `.rte` that does not exist - `outcome: REFUSED` or NOTHING CHANGED, no file written, and the pinned project's count unchanged. A pass is what lets the owner sign the project route under this card; a FAIL is written here word for word, and row 5b-2087's *Owed* stays open **Proof read 2026-12-03 (R5, a cloud session, no Revit) - STILL OWED.** No run on record. `create-family-document` is PROVEN at version 4, but its proof (2026-11-02, Revit 2020, *P1102 MEP*) ran a family template; the project-template route has no negative and no signature under this card (row 5b-2087). |

### The 2026-11-21 run - Revit 2024 (build 24.3.60.12), add-in 0.2.0+c9af86d1

On the owner's PC, the chat pinned to *Project1*, Revit's own unsaved new project (6,007 elements), nothing else
of his open. Families saved to `%TEMP%\heron-work\ox\`.

| # | Release | What was run and what came back | State |
|---|---|---|---|
| OX1 | 2024 | `revit_change CREATE_FAMILY_DOCUMENT`, `templatePath` Metric Generic Model, `savePath` `...\ox\OxFam1.rfa`, Project1 pinned and in front: `outcome: KEPT`, `noGroupOpen` true, `openNext` (null) - the family *OxFam1* opened in a window in this one call, no *"IS SAVED, NOT YET IN A WINDOW"* - and the verdict *"'create-family-document' RAN OUTSIDE THE MODEL ... Heron counted "Project1" before and after it - 6007 element(s) both times - and Revit committed nothing in it ... There is no undo entry for it in "Project1""*. **The owner looked at Project1's Undo list: nothing there.** **Negative**, the same call again (`OxFam1.rfa` now exists): `outcome: REFUSED`, `created` (null), *"... OxFam1.rfa' already exists. Nothing was created and the file was not touched - this never overwrites. Name a new file"*, *"SAID NO AND MADE NOTHING"*. The Activity pane's row and its Undo button were not looked at | **PASS** - the Activity pane not looked at |
| OX2 | 2024 | Project1 pinned, the family *OxFam1* in front (a second document, a family rather than a project): `savePath` `...\ox\OxFam2.rfa` - `outcome: KEPT`, `noGroupOpen` true, *OxFam2* opened, *"RAN OUTSIDE THE MODEL ... 6007 element(s) both times ... no undo entry for it in "Project1""*. The same that morning with *Ducts OI31* pinned and in front, making a PROJECT from `DefaultMetric.rte` (Group OY's *roofjoin-oy*): `noGroupOpen` true, 3,421 elements both times, the new project in front afterwards. The negative (an add-in built before 2026-11-20) was not run: every Revit on this PC has today's add-in | **PASS** for the positive; Undo list of the family in front not looked at; negative NOT RUN |

### Results, 2026-11-26 - Revit 2020, session 32484, add-in 0.3.0.0 (file `df0d401c52ca05f4`), main `02780d9a4`

**Model:** *P1102 MEP* - a FRESH scratch copy of Revit 2020's `rme_advanced_sample_project.rvt` in
`%TEMP%\heron-work\p1102`. Publish and Changes were on (the owner's switches, set at this Revit's start).

| Row | Result |
|---|---|
| OX3, run 2026-11-26 | **PASS** - `validate --write --allow-publish`, `nameContains=M_Rectangular Elbow`, folder `%TEMP%\heron-work\ox3-export` (empty before): `saved` **2**, `savedAs` 2, `refused` empty - *M_Rectangular Elbow - Mitered.rfa* and *M_Rectangular Elbow - Radius.rfa* written. The phase reads *"run with NO transaction group open in the model it was aimed at (noGroupOpen, D-192); Heron counted that model before and after it and found it unchanged"*, and the draft says so. Negative `ZZZNOTHINGHERE`: `saved` 0, nothing written. The proof draft for `export-families` v2 passes `accept`'s evidence check - waiting for the owner. |

**Signed 2026-11-26 by Ajmal PS** (his typed word in chat, "Yes, sign four"; signature put on by the session): `export-families` v2, card(s) PROVEN.
