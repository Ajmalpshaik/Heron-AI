# Needs checking — Group PI

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone. **The
> register's rules, and every group's place in it, are on that page.** A new row for this group goes in
> this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads it back
> into the register for every tool that reads it, so a row here is seen exactly as it was seen there.

## Group PI - CREATE_GRIDS version 4: what was made is said in findings, and refused holds a refusal and nothing else - DRAFT until proved (2026-11-21)

**Tracked as GitHub issue [#1036](https://github.com/Ajmalpshaik/Heron-AI/issues/1036) since 2026-11-21** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** on 2026-11-21, on the owner's PC (Revit 2024, the scratch project `roofjoin-oy`), one grid named
*Wing* drawn between two points and kept came back with `refused` holding *"1 grid line(s) drawn between
the points given, each one level"* - [row 5b-1948](../fragment-issues/row-5b-1948.md), issue
[#1174](https://github.com/Ajmalpshaik/Heron-AI/issues/1174). Version 3 did it on purpose in all three of
its ways of making grids. Version 4 says what was made in a new output, `findings`, word for word as
version 3 said it in `refused`, and leaves `refused` a reason nothing was made. That changed the C# of a
PROVEN card, so it went back to DRAFT at version 4, on the owner's standing word that a real defect is
fixed even though the proof goes stale; version 3's proof (2026-11-02, P1102 MEP, Revit 2020) is kept on
the card as the record ([D-30](../DECISIONS.md)).

| Tool | Was | Now | Row | Checks |
|---|---|---|---|---|
| [`create-grids`](../../brain/fragments/create-grids/fragment.yaml) (`CREATE_GRIDS`) | PROVEN v3 | DRAFT v4 | [5b-1948](../fragment-issues/row-5b-1948.md) | PI1 to PI4 |

It compiles on every release it claims, 2020 to 2027 (`tools/check-fragments-compile.py`, in a cloud
container, 2026-11-21), and `tests/test_grid_and_copy_values.py` reads where each sentence goes. **None
of it has run in Revit.** The card's own `tests/cases.yaml` holds the same cases, marked NOT RUN.

**The model - Heron builds it, and it is nobody's work.** A new scratch project from Revit's default
template, on Revit 2024 (where the fault was seen) and then Revit 2020, saved under `%TEMP%\heron-work\pi`.
Every run is ROLLED BACK - no check here keeps a grid. While the card is DRAFT, `revit_change` refuses
it ([D-117](../decisions/D-117.md)): each run goes through the proving client as a rolled-back preview.

**Matched to the recorded proofs, 2026-12-03 (session R5, a cloud session with no Revit; issue #1036).** Each item below was read against its card as `main` (e6d56b1) holds it, and is struck only where a recorded run did the item's own case - positive and negative - or where the item says it is answered another way. Nothing was run on a model; no card, no proof and no signature was changed. `create-grids` is now version 5 and PROVEN (2026-11-26, Revit 2020). Its proof ran PI2's positive on Revit 2020; PI1, PI3 and PI4 were not run on any version since 4. Re-run on the current version: PI1, PI3, PI4. PI2 stays owed for its Revit 2024 half.

| ID | Do this | Pass looks like |
|---|---|---|
| **PI1** | *Positive, between points - the call seen on 2026-11-21.* `gridLines=4000,-6000,0; 8000,-6000,0` and `gridNames=Wing`, every other value left out | `created` 1 item, `namedAs` [Wing]; **`refused` 0 items**; `findings` one item, *"1 grid line(s) drawn between the points given, each one level"*. Version 3 put that line in `refused` - if it is there, this FAILS **Proof read 2026-12-03 (R5, a cloud session, no Revit) - RE-RUN ON NEW VERSION.** `create-grids` is now version 5 and PROVEN (D-207, row 5b-1879 item 4; signed 2026-11-26, Revit 2020, *Night Rig 1126*). Its proof ran bay spacings, not two points with `gridNames`, so the 2026-11-21 call that this item repeats has not been run on any version since. **RUN 2026-12-09 night, Revit 2024 (session 72052, add-in 0.5.0.0), QY Rig 1209 (a scratch project from Revit 2024's MEP template, no grid named Wing), `batch-prove --release 2024` on the pi job file with `in:` typed, rolled back - PASS.** `created` 1, `namedAs` [Wing], `refused` 0, `skipped` 0, `findings` *"1 grid line(s) drawn between the points given, each one level"*. Signed by Ajmal PS on his standing word as `create-grids`' Revit 2024 entry of `proof.releases`. |
| **PI2** | *Positive, bay spacings.* `spacingsAcross=6000, 6000`, `spacingsUp=6000, 6000`, `firstLetter` and `firstNumber` names the project does not hold | `created` 6 items; `refused` 0 items; `findings` one item, *"2 spacing(s) across gave 3 lettered grid(s), and 2 spacing(s) up gave 3 numbered grid(s). Spacings are GAPS ..."* **Proof read 2026-12-03 (R5, a cloud session, no Revit) - STILL OWED - Revit 2024 half.** Version 5's proof (2026-11-26, Revit 2020, *Night Rig 1126*) ran this item's own positive: `spacingsAcross=6000, 6000`, `spacingsUp=6000, 6000`, `firstLetter=Q`, `firstNumber=91` - `created` 6 items, `refused` 0 items, `findings` one item *"2 spacing(s) across gave 3 lettered grid(s), and 2 spacing(s ..."*. That is Revit 2020 on version 5; the group asks Revit 2024 first and then 2020, and the card has moved from version 4. Not struck, because the release is not the one the item names first - the owner may count it. |
| **PI3** | *Positive, radial.* `centreMm=0,0`, `radiiMm=6000`, `spokeAnglesDegrees=0, 180`, `startDegrees=0`, `endDegrees=90` | `created` 3 items - one arc, two spokes; `refused` 0 items; `findings` two items - the arcs and spokes with the names Revit gave them, read back, and *"the spoke at 180 degrees lies outside the arcs' sweep - drawn as asked"*. **RECORD** whether `radialNotes` also arrives in the reply as a list of its own, and how many times the spoke's line is printed **Proof read 2026-12-03 (R5, a cloud session, no Revit) - RE-RUN ON NEW VERSION.** `create-grids` is now version 5; no radial run is on record on any version since version 4. Row 5b-1941's library-wide fix (a list printed once) also waits on this item's count of how often the spoke's line is printed. |
| **PI4** | *Negative.* `gridLines=0,0,0; 30000,0,500` | Refused before anything is made: `refused` names 500 mm and says a grid is a vertical plane; `created` 0 items; **`findings` 0 items** - a refusal says nothing was made, and nothing in the answer says it was; the project's grid count unchanged **Proof read 2026-12-03 (R5, a cloud session, no Revit) - RE-RUN ON NEW VERSION.** Version 5's proof negative was no spacings given (`refused` *"no spacings given in either direction - nothing to set out"*, `created` 0, `findings` 0 items), not this sloped grid with a 500 mm end; this item's refusal naming 500 mm is not on record. **RUN 2026-12-09 night, Revit 2024 (session 72052, add-in 0.5.0.0), QY Rig 1209 (a scratch project from Revit 2024's MEP template, no grid named Wing), `batch-prove --release 2024` on the pi job file with `in:` typed, rolled back - PASS.** `created` 0, `findings` 0 items, `refused` *"line 1: the two ends are 500 mm apart in height. A grid is a VERTICAL PLANE ... Nothing was created"*. |

**Signing, once PI1 to PI4 pass:** the proof is written by `tools/batch-prove.py` with the owner, and
`heron-status` set to PROVEN in the same change - never by a session, and never on a working model.

### Ready to run (2026-12-09)

Written 2026-12-09 by session J22 in a cloud session with **no Revit** - nothing here has run. For `create-grids`
**version 5** (PROVEN 2026-11-26 on Revit 2020), on **Revit 2024**, as D-131's proof on one more release. A new
project from Revit 2024's default template, saved under `%TEMP%\heron-work\pi` - **not** `roofjoin-oy`, which
holds the kept grid *Wing*. Ask to Keep off. Every run is rolled back.

1. **PI1 and PI4** - job file [`tools/jobs/pi-create-grids-v5-revit2024-2026-12-09.yaml`](../../tools/jobs/pi-create-grids-v5-revit2024-2026-12-09.yaml)
   (fill `in:` with the project's title - marked `OWNER:` in its header):
   `python tools/batch-prove.py tools/jobs/pi-create-grids-v5-revit2024-2026-12-09.yaml --release 2024 --dry-run`, then the same with
   `--session <pid>` in place of `--dry-run`. *Look at* the run record's `refused`, `findings` and `skipped` on both phases, not only
   the verdict. *Pass:* PI1 `created` 1, `namedAs` [Wing], `refused` 0, `skipped` 0, `findings` the one *"1 grid line(s) drawn
   between the points given, each one level"*; PI4 refused naming 500 mm, `created` 0, `findings` 0. *Fail:* that line in
   `refused`, or anything in PI4's `findings`.
2. **PI2** (its Revit 2024 half) and **PI3** - the two rolled-back `fragment` lines in that file's header, one after the other.
   *Pass* is in each item above. For PI3 **record** whether `radialNotes` comes as a list of its own and how many times the
   spoke's line is printed.
3. On a PASS of step 1, the owner signs: `python brain/heron_validate.py accept create-grids --release 2024 --by "Ajmal PS"`.
