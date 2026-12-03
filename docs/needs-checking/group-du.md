# Needs checking — Group DU

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-10-13 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group DU - a layer's material and function: `SET_COMPOUND_LAYER_WIDTH` version 2 sets a wall, floor, roof or ceiling type's layer material, function and width, finds a layer by function, reads and checks (2026-10-13)

**Tracked as GitHub issue [#993](https://github.com/Ajmalpshaik/Heron-AI/issues/993) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

[FRAGMENT-ISSUES row 5b-449](../fragment-issues/section-5b-rows-426-450.md). Heron could not give a layer of a
type a material - the house in Project2 got its colours by painting faces. `SET_COMPOUND_LAYER_WIDTH` (FRG-ELE-070)
was widened rather than a card added: `material` and `layerFunction` are new values, BLANK for "leave it", and
`checkOnly` an optional bool. It went from PROVEN to DRAFT, because its code changed.

**Measured on Revit 2020 only, 2026-10-13, Project1 (unsaved, session 18392)**, on a NEW type
`TRG_Wall_Proof_Layer_Material` duplicated from `Generic - 200mm`: layer 0 set to `Brick, Common` and KEPT, read
back by `REPORT_COMPOUND_STRUCTURE`; `TRG_Material_White_Render` refused with nothing changed, read back the same way;
the other modes rolled back. The rolled-back proof run is recorded (fingerprint `b5eacdcd6e0fa9fb`) - a copy is in
the main checkout's `brain/proof-drafts/runs/` and in `%TEMP%\heron-work\layer-material\keep`. Every fragment
compiles on all eight releases.

Never on a working project. With `HERON_CLIENT_ID=heron-pc`, `--session <process id>` when two Revits are
connected, and `< /dev/null` on every line.

| # | Run | Look for |
|---|---|---|
| ~~**DU1**~~ | The signature, on the owner's word only, from a checkout holding this code (the main checkout once… — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | the draft's fingerprint is the card's (python brain/heron_fragment.py --show… |
| **DU2** | **Revit 2024**, a duplicated FLOOR type of three or more layers: `layerIndex` -1, `layerFunction` "Finish 1", `material` a name the project holds | the finish layer - not layer 0 unless it is the top - holding the material, read back by `REPORT_COMPOUND_STRUCTURE` (its lines count from 1) **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 3.** `SET_COMPOUND_LAYER_WIDTH` moved on since this check was written. It went from version 2 to version 3 and is PROVEN there (2026-11-07); a layer given a material and a function was not part of that proof. |
| **DU3** | A type with two layers of one function, `layerIndex` -1 and that function; and a curtain wall type | the first refused naming both numbers; the second refused as having no layers. Nothing changed in either **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 3.** `SET_COMPOUND_LAYER_WIDTH` moved on since this check was written. It went from version 2 to version 3 and is PROVEN there (2026-11-07); a layer given a material and a function was not part of that proof. |
| **DU4** | A duplicated type with walls placed, then a material changed | the finding counts the walls placed, and every one of them shows the new material in a shaded view - it is a TYPE change **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 3.** `SET_COMPOUND_LAYER_WIDTH` moved on since this check was written. It went from version 2 to version 3 and is PROVEN there (2026-11-07); a layer given a material and a function was not part of that proof. |
| **DU5** | The same layer edited by hand in Edit Assembly on a second copy of the type | both copies read the same in `REPORT_COMPOUND_STRUCTURE` - the second route D-30 asks for where one exists **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 3.** `SET_COMPOUND_LAYER_WIDTH` moved on since this check was written. It went from version 2 to version 3 and is PROVEN there (2026-11-07); a layer given a material and a function was not part of that proof. |
| **DU6** | DU2 on **Revit 2027** | the same answers. Compiled on every declared release; what Revit DOES was measured on 2020 only **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 3.** `SET_COMPOUND_LAYER_WIDTH` moved on since this check was written. It went from version 2 to version 3 and is PROVEN there (2026-11-07); a layer given a material and a function was not part of that proof. |
