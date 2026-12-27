# Needs checking — Group QK

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone. **The
> register's rules, and every group's place in it, are on that page.** A new row for this group goes in
> this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads it back
> into the register for every tool that reads it, so a row here is seen exactly as it was seen there.

## Group QK - CREATE_CURTAIN_SYSTEM version 2: a curtain system on chosen mass faces - sloped, by number, all but some - never over a face already glazed - DRAFT until proved (2026-11-24)

**Tracked as GitHub issue [#994](https://github.com/Ajmalpshaik/Heron-AI/issues/994) since 2026-11-24** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Written back 2026-12-27, read on the card files - nothing was run in Revit.** Today:
`create-curtain-system` PROVEN, version 2. Where this page gives a card named here another status or
version, that was true when it was written. No check is struck by this: a card's proof is one recorded run,
and each row asks its own. A DRAFT is a label and not a gate since [D-249](../decisions/D-249.md), so no
chat refuses a card for being DRAFT.

**LOCAL work - it needs Revit on the owner's PC.** A cloud session cannot run any of it.

**Why:** [row 5b-2020](../fragment-issues/row-5b-2020.md), issue [#1344](https://github.com/Ajmalpshaik/Heron-AI/issues/1344).
On Revit 2024, on a folded mass of 14 faces, `faces=vertical` left its 3 tilted faces bare, and `faces=all` would
have laid a second curtain system over the 7 faces already glazed and glazed the roof and the cantilever soffit,
which had to stay solid. [`create-curtain-system`](../../brain/fragments/create-curtain-system/fragment.yaml)
(FRG-ELE-127) **version 2**, written in a cloud session:

- `faces` takes **vertical** (the default), **top**, **underside**, **sloped** (tilted or curved), **all**, face
  **numbers** (*"3, 5 and 9"*, *"4 to 7"*), joined (*"vertical and sloped"*) or taken away (*"all but top and
  underside"*). Numbers need one host.
- Every reply - dry run, refusal, run - **lists the host's faces numbered**: kind, the way it looks (compass point in
  the model's own directions, and its tilt), area, any curtain system it already carries, and which are asked.
- **A face asked that already carries a curtain system refuses the whole call** (`alreadyGlazed`), naming the glazed
  faces and the bare ones. The owner chose refusing over skipping the glazed faces, 2026-11-24, Ajmal: *"A"*. Revit gives a curtain system no host face to read back, so it is found from the standing
  system: each curtain grid is read cell by cell, and the host face holding the middle of every edge of a cell, to
  within 5 mm, is the face that grid sits on.

Version 1 was PROVEN on 2026-11-01 (Group JM); its C# changed, so it is DRAFT again (D-30).

**What is done and what is not.** It compiles for all eight releases 2020 to 2027
(`tools/check-fragments-compile.py`, cloud container, 2026-11-24) - so `CurtainGrid.GetCurtainCells`,
`CurtainCell.CurveLoops`, `Face.Project` and `IntersectionResult.Distance` are on every release. Routing measured main
against the branch on all four backends, 16 frozen sentences: lexical unchanged; both re-ranked backends gain
*"glaze the tilted faces of the mass"* and *"glaze the mass but leave the roof and soffit solid"*; **the model
backend loses the first** to `CREATE_WALLS_BY_FACE` - a dead heat on main (words #1, nearness #2 against words
#2, nearness #1) that only the PROVEN status nudge decided, gone with the card's return to DRAFT. QK10's
signature gives it back. **Not tested in Revit.** `revit_change`
refuses the write until QK10 is signed.

**What the run must show (assumed, not measured):**
- that a curtain system's cells lie on the host face it was laid on, in the model's coordinates, to within 5 mm -
  so a glazed face is found, and its neighbour is not;
- that an unchanged mass is numbered the same on every read;
- that a folded face reads as *sloped*, and which compass point Revit's +Y gives (project north).

**The model: Group JM's rig, a scratch copy, never a working model** - *Heron JM Curtain.rvt* in
`%TEMP%\heron-work\group-jm` (see [Group JM](group-jm.md) JM0), with one mass added:

| What | How |
|---|---|
| *Heron QK Fold* | Massing & Site > In-Place Mass, named *Heron QK Fold*. On a vertical work plane through y = 0, the closed profile (60000, 0) (72000, 0) (72000, 6000) (66000, 12000) (60000, 12000) in x and z, mm; Create Form, extruded 12000 mm along +Y. Seven faces, derived: 4 upright (x = 60000, x = 72000, y = 0, y = 12000), a top at z = 12000, the underside, and one face tilted 45 degrees from (72000, 6000) to (66000, 12000), looking east and up - 8485 x 12000 mm, 101.8 m2 |

Revit 2020 first, then 2024. [`tools/jobs/create-curtain-system-qk5-qk6-fold-2026-12-09.yaml`](../../tools/jobs/create-curtain-system-qk5-qk6-fold-2026-12-09.yaml)
is QK6 and QK5 together, once QK4 is done. The card's `tests/cases.yaml` has every case in full.

**Matched to the recorded proofs, 2026-12-03 (session R8, a cloud session with no Revit; issue #994).** `create-curtain-system` is still DRAFT at version 2 with only version 1's proof on it; no later night run, group or commit has run it. Nothing is struck - all ten items are still owed. QK9's routing half was measured in the cloud and is written in the item; it is not a Revit check and is left for the PC.

| ID | Do this | Pass looks like |
|---|---|---|
| **QK1** | `host=Heron QK Fold`, `curtainSystemType=Heron JM 1500`, `faces=sloped`, rolled back | `created` 1, `facesAsked` 1, `facesTaken` 1, `alreadyGlazed` 0; the findings list 7 faces numbered - 4 vertical, 1 top, 1 underside, one *"sloped or curved, looks east, 45 deg up from level, 101.8 m2 - ASKED"*. RECORD each face's number **Proof read 2026-12-03 (R8, a cloud session, no Revit) - still owed.** `create-curtain-system` is DRAFT at version 2; its only proof block is version 1's (2026-11-01, TEST MASS, Revit 2020). Nothing recorded has run `faces=sloped`. |
| **QK2** | QK1 with `faces=all but top and underside` | `facesAsked` 5, `facesTaken` 5 **Proof read 2026-12-03 (R8, a cloud session, no Revit) - still owed.** `create-curtain-system` is DRAFT at version 2; its only proof block is version 1's (2026-11-01, TEST MASS, Revit 2020). Nothing recorded has run `faces` as a taken-away set. |
| **QK3** | QK1 with `faces=<the sloped face's number>, <the x = 72000 face's number>` from QK1 | `facesAsked` 2; every face numbered as in QK1 **Proof read 2026-12-03 (R8, a cloud session, no Revit) - still owed.** `create-curtain-system` is DRAFT at version 2; its only proof block is version 1's (2026-11-01, TEST MASS, Revit 2020). Nothing recorded has run face numbers. |
| **QK4** | *By hand, kept:* Model by Face > Curtain System, *Heron JM 1500*, the Fold's four upright faces, Create System; save | One curtain system on the Fold - RECORD its id **Proof read 2026-12-03 (R8, a cloud session, no Revit) - still owed.** A by-hand step on the arrangement; nothing records it done. |
| **QK5** | *The negative - the D-30 negative.* The second file's negative: `faces=all but top and underside` | `created` empty, `alreadyGlazed` 4; `refused` names the four upright faces by number as carrying QK4's curtain system and the sloped face as bare, ending *NOTHING WAS MADE*; still ONE curtain system on the Fold **Proof read 2026-12-03 (R8, a cloud session, no Revit) - still owed.** `create-curtain-system` is DRAFT at version 2; its only proof block is version 1's (2026-11-01, TEST MASS, Revit 2020). Version 1's negative (a curtain system type that is not one) is not this refusal; no `alreadyGlazed` run exists. |
| **QK6** | The second file's positive: `faces=sloped` | `created` 1, `alreadyNear` 1, `alreadyGlazed` 0; the list shows the four upright faces *"carries curtain system <QK4's id>"* **Proof read 2026-12-03 (R8, a cloud session, no Revit) - still owed.** `create-curtain-system` is DRAFT at version 2; its only proof block is version 1's (2026-11-01, TEST MASS, Revit 2020). |
| **QK7** | *The other refusals, rolled back:* `faces=sideways`; `faces=20`; `faces=1, 2` with the tower and the Fold both selected and `host` left out | Each refused before anything is made: naming *"sideways"* and the words it knows; *"has 7 face(s), numbered 1 to 7 - face 20 is not one of them"*; *"Face numbers name the faces of ONE mass"* **Proof read 2026-12-03 (R8, a cloud session, no Revit) - still owed.** `create-curtain-system` is DRAFT at version 2; its only proof block is version 1's (2026-11-01, TEST MASS, Revit 2020). |
| **QK8** | *Version 1 unchanged:* the job file's first job (JM2 and JM9) | Version 1's answers, with the tower's 6 faces listed numbered in the findings; `alreadyGlazed` 0 **Proof read 2026-12-03 (R8, a cloud session, no Revit) - still owed.** `create-curtain-system` is DRAFT at version 2; its only proof block is version 1's (2026-11-01, TEST MASS, Revit 2020). Version 1's proof is the record of what version 1 gave; it was not run on version 2's code. |
| **QK9** | *Routing, on the PC (`model`, re-pointed 2026-11-26: this row asked for `model+rerank`, and [D-201](../decisions/D-201.md) removed the re-ranker):* `heron_lookup` *"put a curtain system on the sloped faces of this mass"* and *"which faces of this mass already have a curtain system"* *(Re-pointed again 2026-11-26: [D-203](../decisions/D-203.md) removed `model` as well, so the PC ranks on `lexical`, the one search every PC and CI share - the run owed is on `lexical`, and its search half is the same answer in any checkout of the same commit.)* | The first `CREATE_CURTAIN_SYSTEM`. RECORD where the second lands: in the cloud it reached `CREATE_CURTAIN_SYSTEM`, a write, on main too - [row 5b-2028](../fragment-issues/row-5b-2028.md) **Proof read 2026-12-03 (R8, a cloud session, no Revit) - still owed.** Measured here on 2026-12-03 at `e6d56b1` with `heron_lookup` (words plus lexical nearness; the model backend is gone, D-203): *"put a curtain system on the sloped faces of this mass"* reaches `CREATE_CURTAIN_SYSTEM` (words #1, nearness #1). *"which faces of this mass already have a curtain system"* asked as a plain request still reaches `CREATE_CURTAIN_SYSTEM`, a write, with `REPORT_CURTAIN_ELEMENTS` (PROVEN, READ) second; asked as a question - the way a chat should ask it - it reaches `REPORT_CURTAIN_ELEMENTS` first. Not struck: the item says the PC, and a cloud measurement is not the recorded run. |
| ~~**QK10**~~ | ~~The signature, on the owner's word only, after QK1, QK5, QK6 and QK8 | `python brain/heron_validate.py accept create-curtain-system --by "Ajmal PS"` **Proof read 2026-12-03 (R8, a cloud session, no Revit) - still owed.** Waits on QK1, QK5, QK6 and QK8; the card is still DRAFT. **SIGNED - audit 2026-12-09 (A25, a cloud session, no Revit), from the proof on main:** `create-curtain-system` version 2 is PROVEN, signed Ajmal PS 2026-12-05 (Revit 2024 24.3.60.12, *S1205 Blank*, session 9636) - positive `faces=vertical` on mass 1595658, `created` 1, `facesTaken` 4; negative a wall as host, refused, nothing made. The signature came BEFORE QK1, QK5, QK6 and QK8, which that proof does not answer (no `faces=sloped`, no face numbers, no face already glazed): those four stay owed as checks of version 2's face choice.~~ |

**Closing:** the card goes back to PROVEN only with its positive, its negative and a person's name (D-30); its rows
here are struck with the release, model and date.

### Ready to run (2026-12-09)

Prepared 2026-12-09 in a cloud session with no Revit (J31) - **NOT RUN, nothing here is a result.** The rig is
Group JM's *Heron JM Curtain* on Revit 2020 with *Heron QK Fold* added (table above). Write each result into its
row above with the release, the model and the date. **Order matters: QK1 to QK3 and QK7 BEFORE QK4.**

1. **QK1 and QK7 (a)** - job file, rolled back, Fold still bare:
   `python tools/batch-prove.py tools/jobs/qk-curtain-faces-heron-jm-revit2020-2026-12-09.yaml --release 2020 --session <2020 pid> --report <json>`.
   Write down every face number the findings list.
2. **QK2, QK3, QK7 (b) and (c)** - in the chat, Ask to Keep ON, press **Discard** every time:

| Check | Type in the chat | Pass | Fail |
|---|---|---|---|
| QK2 | *"Put a Heron JM 1500 curtain system on Heron QK Fold, all faces but top and underside."* | `facesAsked` 5, `facesTaken` 5, `alreadyGlazed` 0 | Any other count |
| QK3 | *"Put a Heron JM 1500 curtain system on Heron QK Fold, faces N and M."* - N the sloped face's number, M the x = 72000 face's, both from step 1 | `facesAsked` 2; every face numbered as in step 1 | Another count, or the numbers moved |
| QK7 (b) | *"Put a Heron JM 1500 curtain system on Heron QK Fold, face 20."* | Refused: *"has 7 face(s), numbered 1 to 7 - face 20 is not one of them"*; nothing made, no Keep box | Anything made |
| QK7 (c) | Select *Heron JM Tower* and *Heron QK Fold*: *"Put a Heron JM 1500 curtain system on faces 1 and 2 of the selected masses."* | Refused: *"Face numbers name the faces of ONE mass"*; nothing made | Anything made |

3. **QK4** - by hand, KEPT: Massing & Site > Model by Face > Curtain System, type *Heron JM 1500*, click the Fold's
   four upright faces, Create System; save. Select it and write its id here.
4. **QK8, then QK6 and QK5** - two job files, rolled back. Each writes the card's one run record, so keep each `--report`
   and give the second `--replace`:
   `python tools/batch-prove.py tools/jobs/create-curtain-system.yaml --release 2020 --replace --session <2020 pid> --report <json>` (QK8), then
   `python tools/batch-prove.py tools/jobs/create-curtain-system-qk5-qk6-fold-2026-12-09.yaml --release 2020 --replace --session <2020 pid> --report <json>` (QK6, QK5).
   Pass: QK8 - version 1's answers with the tower's 6 faces numbered, `alreadyGlazed` 0; QK6 - `created` 1,
   `alreadyNear` 1, the four upright faces *"carries curtain system <QK4's id>"*; QK5 - `created` empty,
   `alreadyGlazed` 4, *NOTHING WAS MADE*, still ONE curtain system on the Fold.
5. **QK9** - in a chat on the PC, ask Heron (no model needed): *"put a curtain system on the sloped faces of this
   mass"* and *"which faces of this mass already have a curtain system?"*. Pass: the first lands on
   `CREATE_CURTAIN_SYSTEM`. RECORD where the second lands - a write there is row 5b-2028's finding, not a pass.
