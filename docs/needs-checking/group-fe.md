# Needs checking — Group FE

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-10-17 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group FE - change a value and keep a face where it is: `SET_PARAMETER_VALUES_BY_ID` version 3, `keepFace` (2026-10-17)

**Tracked as GitHub issue [#907](https://github.com/Ajmalpshaik/Heron-AI/issues/907) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

[Row 5b-610](../fragment-issues/section-5b-rows-601-625.md). `SET_PARAMETER_VALUES_BY_ID` (FRG-PAR-027) was
PROVEN at version 2 and is **DRAFT at version 3**; version 2's proof is kept on the card as a record. Version 3
adds one optional input, `keepFace`: `outside` - the face looking out of the building - or `left`, `right`,
`top`, `bottom`, `near` or `far` of a named view (`left of Section 3`). Before the write each element's face is
measured off its geometry; after the write and a regeneration it is measured again and the element is moved
back by exactly the difference, in the same transaction - **one undo entry** - and measured a third time. A
face not back within 0.1 mm throws and takes every row back. Left out, `keepFace` reads `none` and the run is
version 2's.

**Why.** On 2026-10-15/17 the owner set the instance `Wall Width` of 18 openings
(`TRG_GEN_CutOut_Rectangular_HVAC : 12.5mm Cutout Buffer`, a real project, Revit 2020) from 255.5 or 260 to
100 and kept the outside face. By hand: this tool once and `MOVE_ELEMENTS` five times - six undo entries - and
13 of the 18 held 255.5 while Revit showed 260, so a move worked out from the shown value was 2.25 mm out.

**What is built and what is not run.** The fragment compiles for all eight releases 2020 to 2027
(`tools/check-fragments-compile.py`, 2026-10-17, in the cloud), and the job file below reads `WOULD RUN` under
`batch-prove --dry-run`. Routing was measured main against branch (5b-610). **None of it has run in Revit.**
Every number below about what Revit does is the design's, not a measurement.

**A NEW SCRATCH PROJECT, never a working model - and never any `4355-*` model.** With
`HERON_CLIENT_ID=heron-pc`, `--session <process id>` when two Revits are connected, and `< /dev/null` on
every command line.

| # | Run | Look for |
|---|---|---|
| **FE1** | Arrange, **Revit 2020**: a new project from the default metric template, saved as **Heron Keep Face Test**. Project Units > Length rounded to **10 mm**. On Level 1: a 250 mm **exterior** wall, a floor with **Structural** ticked on **one side** of it only (the inside), and a 250 mm **interior** wall with that floor on **both** sides. A new **Generic Model** family: a box whose depth is an instance length parameter **Wall Width**, two reference planes **equal** about the origin (the way the real opening shrinks about its LocationPoint); load it and place one in each wall at mid-height, depth across the wall, **Wall Width 255.5**. Mark **BOX-OUT** in the exterior wall, **BOX-MID** in the interior one | Properties shows Wall Width **260** for both - the rounding trap is in place. A dimension from a grid to BOX-OUT's outside face, written down |
| **FE2** | `python tools/batch-prove.py tools/jobs/keep-face-scratch-2026-10-17.yaml --dry-run`, then without `--dry-run` | Positive `written` 1; in `resultJson` the readBack entry's `face`: side outside, `writeMovedItMm` **-77.75**, `movedBackMm` **77.75**, `offByMm` 0, `signs.slab` naming the floor. Negative (BOX-MID) `written` 0 and `refused` saying **none of the three signs of the outside applies**. Afterwards BOX-OUT still reads 260 and its dimension is unchanged - both legs are rolled back |
| **FE3** | The **second route** (D-30), by hand: `revit_change` with BOX-OUT's row and `keepFace` `outside`, through `try-once` (D-119), and press **Keep** | The grid-to-outside-face dimension from FE1 **unchanged to the millimetre**; the inside face moved 155.5 mm; Wall Width reads 100. **One** entry in Revit's undo list, `Heron: ...` - Ctrl+Z once puts the value **and** the position back |
| **FE4** | FE3's row with `keepFace` **left out** | Version 2's answer: BOX-OUT shrinks about its centre, **both** faces move 77.75 mm, nothing is moved, and `resultJson` has **no** `keepFace` key. Ctrl+Z |
| **FE5** | A view side: BOX-OUT's **Height** (or any length that moves a face up or down) with `keepFace` `bottom of South` | The bottom face where it was, the top moved by the whole change. Then `left of No Such View`: nothing written, the reply names the view |
| **FE6** | The refusals, nothing written each time: BOX-OUT **pinned** with `keepFace` `outside` by id; `keepFace` `left` with no view; BOX-OUT in a **model group** | Each names its reason in words - pinned, needs a view, in a model group - and the model is unchanged |
| **FE7** | The other two signs, on the same scratch project: link a second new project holding a **20 mm** wall 15 mm outside the exterior wall, and draw two ducts **inside** within 3 m of BOX-OUT; run FE3 again | `signs.skin` names the 20 mm linked wall and `signs.ducts` counts the ducts inside (each by its point nearest the box); all three agree. Then move the 20 mm wall to the **inside**: the signs disagree and the run refuses, naming what each found |
| **FE8** | FE2 on **Revit 2024** and **2027** | The same answers. Compiled on eight releases here; what Revit DOES was measured on none |
| ~~**FE9**~~ | The signature, on the owner's word only, after FE2 to FE7 | `python brain/heron_validate.py accept set-parameter-values-by-id --by "Ajmal PS"` - and only then may the card go back to PROVEN **STRUCK 2026-12-03 (R2, a cloud session, no Revit) - the sign step is done: set-parameter-values-by-id is PROVEN at version 11, signed by Ajmal PS on 2026-11-24 (Revit 2020), positive and negative on the card - FE2 to FE7 stay as their rows say; nothing was run again** |

**Ready to run (2026-12-09)** - J7, a cloud session, no Revit; nothing here was run. `set-parameter-values-by-id` is PROVEN at version 11, signed on Revit **2024** - so FE2 on 2020 and 2027 runs with `--release`, and on 2024 it answers ALREADY. All on **Heron Keep Face Test** (FE1).

- **FE1** - by hand, Revit 2020, exactly as the row says. **Pass:** Properties shows Wall Width 260 for BOX-OUT and BOX-MID; the grid-to-outside-face dimension written down.
- **FE2** - job file [`keep-face-scratch-2026-10-17.yaml`](../../tools/jobs/keep-face-scratch-2026-10-17.yaml), reused (its `rows` and `keepFace` are version 11's inputs): `python tools/batch-prove.py tools/jobs/keep-face-scratch-2026-10-17.yaml --release 2020 --dry-run < /dev/null` (J7 read: `1 job(s): 1 WOULD RUN`), then without `--dry-run`. **Pass:** as the row - `movedBackMm` 77.75, `offByMm` 0; the negative (BOX-MID) refused, *none of the three signs*. **Fail:** any other verdict, or BOX-OUT not 260 afterwards.
- **FE3** - chat, Ask to Keep **on**. Select BOX-OUT. Type: *"Set Wall Width of BOX-OUT to 100, keeping its outside face where it is."* Press **Keep**. **Pass:** FE1's dimension unchanged to the millimetre, Wall Width 100, **one** `Heron: ...` entry in the Undo list; Ctrl+Z once puts value **and** position back. **Fail:** the dimension moved, or two undo entries.
- **FE4** - *"Set Wall Width of BOX-OUT to 100."* (no face). **Pass:** both faces move 77.75 mm, nothing moved, no `keepFace` in `resultJson`. Ctrl+Z.
- **FE5** - *"Set the Height of BOX-OUT to <a new value>, keeping its bottom face in the South elevation where it is."* **Pass:** bottom where it was. Then *"... keeping its left face in No Such View"*: nothing written, the view named. Ctrl+Z.
- **FE6** - pin BOX-OUT, FE3's sentence; then *"... keeping its left face"* with no view; then BOX-OUT in a model group, FE3's sentence. **Pass:** each refused in words - pinned, needs a view, in a model group - nothing changed.
- **FE7** - arrange as the row (a linked 20 mm wall outside, two ducts inside), FE3's sentence. **Pass:** `signs.skin`, `signs.ducts` and the slab agree. Move the linked wall inside, again: refused, naming what each sign found. Discard.
- **FE8** - FE2's job on 2027: `--release 2027` (J7 dry-run: `1 job(s): 1 WOULD RUN`). On **2024**: `--release 2024` answers ALREADY, so run FE3's sentence there instead. **Pass:** the same answers as FE2. DW6's job writes the same `@2027` record: run one, or `--replace`.

**Written back 2026-11-12, read in a cloud container (no Revit) - nothing was run here.** Since this group was
written: `SET_PARAMETER_VALUES_BY_ID` reads PROVEN on its card, at version 7 - its `proof` block is signed by Ajmal
PS, 2026-11-02, on Snowdon Towers Sample Architectural (34,509 elements), Revit 2024, session 57392. So where this
page calls a card named here DRAFT, or says nothing has run in Revit, that was true when it was written and is out of
date as a statement about the card. Whether FE1 to FE9 were what that proof ran is NOT sorted here: for the owner.
