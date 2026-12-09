# Needs checking — Group SI

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-12-03 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group SI - a scope box on grids, levels and reference planes, a curtain system type read back, and the Model Dashboard's duplicate marks - BUILT, NOT RUN IN REVIT (2026-12-03)

**Tracked as GitHub issue [#1715](https://github.com/Ajmalpshaik/Heron-AI/issues/1715) since 2026-12-03** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** the owner's answers of 2026-12-03 on issues [#1012](https://github.com/Ajmalpshaik/Heron-AI/issues/1012) (WN-64,
WN-67) and [#1013](https://github.com/Ajmalpshaik/Heron-AI/issues/1013) (WN-70), [D-229](../decisions/D-229.md). Built in a
cloud container with no Revit (session B16): [`assign-scope-box-to-view`](../../brain/fragments/assign-scope-box-to-view/fragment.yaml)
version 2 and [`report-curtain-wall-type`](../../brain/fragments/report-curtain-wall-type/fragment.yaml) version 3 - both
were PROVEN, both back to DRAFT with their proofs kept as the record - and the dashboard's *Duplicate marks* board
([docs/40 §21.23](../40-heron-companion.md)), which reads through `REPORT_MODEL_DASHBOARD` and changes no C#. Every fragment
compiles on 2020 to 2027 (`tools/check-fragments-compile.py`, 2026-12-03); the add-in's new `CurtainSystemType` row and
`HeronBindingNote.AbsentValue`'s two new spellings compile on every release (`tools/check-compile.py`) and the pure rule is
checked in `tests/test_binding_note.py`. **Nothing here has run in Revit.**

**Where:** Revit 2024 (any release will do), the add-in from `main` once this merges (`python tools/heron-ready.py`). A
**scratch copy** of a model with a scope box, grids and levels, a mass with a curtain system on one face, and doors with
two marked the same. The owner presses Keep or Discard for SI1.

| ID | Do this | Pass looks like |
|---|---|---|
| **SI1** | `assign-scope-box-to-view` version 2, the cases in its `tests/cases.yaml` marked SI1: three grids and a level selected, scopeBoxName a box drawn by hand, onDatums true, no views named. **Negative:** two grids selected, two plans named, onDatums left out | Positive: `datumsAssigned` 4, each datum's Scope Box reads the box on a fresh read and the grids are cut to it in a plan; one undo takes it back. Negative: `assigned` 2, `datumsAssigned` 0, **the grids' Scope Box unchanged**. **FAIL:** a selected grid changed by a request about views **Run 2026-12-03 night (Revit 2024 build 24.3.60.12, Heron session 14440, add-in 0.4.0.0 built from main 0e055742, the owner's laptop; *Snowdon Towers Sample Architectural*, in memory, never saved; rolled back) - POSITIVE HELD ON GRIDS ONLY, NOT STRUCK.** The model's own boxes (*Views Overall*, *Levels*, *Grids*) were used, none drawn by hand; 16 grids in `FloorPlan: L2` selected, no level, `scopeBoxName=Levels`, `onDatums=true`: `datumsAssigned` 16, `assigned` 0, `refused` 0. A fresh read of each grid's Scope Box cannot follow a rolled-back run, and no undo was looked at. Negative run was a box name the model does not have (`ZZZ NO SUCH BOX`): refused, `datumsAssigned` 0 - NOT this item's negative (two grids, two plans named, `onDatums` left out), which is still owed. The card was signed on that D-30 pair - Signed as Ajmal PS on his standing word *"If it is proven, you can sign it"* (2026-12-03); the card stays DRAFT until the owner promotes it. Run record `brain/proof-drafts/runs/assign-scope-box-to-view.json`. |
| **SI2** | `report-curtain-wall-type` version 3, the cases marked SI2: a curtain system type named as `curtainSystemType`, the same type open in Type Properties. **Negative:** a curtain wall type and a curtain system type both named | Positive: `settings` reads Grid 1 and Grid 2 as Type Properties shows them and ends "read by ..." - **write down which ids answered**; `wallsOfType` counts the curtain systems. Negative: refused naming both types, nothing read. **FAIL:** a setting that does not match Type Properties, or one type read in silence when two were named **NOT RUN 2026-12-03 night (Revit 2024 build 24.3.60.12, Heron session 14440, add-in 0.4.0.0 built from main 0e055742, the owner's laptop).** The add-in deployed is older than version 3: the run was answered *"CurtainSystemType is not one of them yet"* and asked for values. Needs the add-in rebuilt from main and Revit restarted - the owner's morning list. |
| **SI3** | The Model Dashboard, *Duplicate marks* board (`revit_model_dashboard board=marks`), on a model with two doors marked the same and one window marked as one of them. **Negative:** the same with every door mark different | Positive: a *Doors with a Mark another one has* row worth a look, counting 2, naming the mark, its ids selecting the two doors; the window not counted with them. Negative: that row *none found*. **FAIL:** a blank Mark counted as a duplicate, or a door and a window counted as one |
| ~~**SI4**~~ | Write, once SI1 and SI2 pass: a proof for each card with its SA run as the positive case and its negative as the negative, signed by the owner, and promote them | both cards PROVEN at their new versions **Settled 2026-12-09 (audit, no run): both cards are PROVEN at their new versions on main** - `assign-scope-box-to-view` version 2, proof 2026-12-03 on *Snowdon Towers Sample Architectural*, Revit 2024; `report-curtain-wall-type` version 3, proof 2026-12-05 on *S1205 Blank*, Revit 2024 (each card's `proof:` in its `fragment.yaml`). Those proofs used other cases than SI1 and SI2, which stay owed in full. |

### Ready to run (2026-12-09)

**No job file:** both cards are PROVEN at these versions, so `tools/batch-prove.py` answers `ALREADY` and sends nothing - it has no switch for a PROVEN card, on purpose. Every check below is done in the chat. **Before:** `python tools/heron-ready.py` (add-in from `main`), restart Revit, open a **scratch copy** of a sample model (never a job model), Ask to Keep **on** for SI1. Write each element's id down before you start.

**SI1 - what is still owed: the level, a fresh read, the undo, and this item's own negative.** Draw one scope box by hand in a plan first. Select three grids and one level (the level from an elevation).

- Type: *"Put scope box `<your box>` on the selected grids and level."* - press **Keep**.
- Then type: *"Read the Scope Box of the selected grids and level."*
- Look in a plan: the three grids are cut to the box. Then press **Undo** once in Revit and look again.
- **Pass:** the answer says 4 datums done, 0 views; the fresh read gives `<your box>` for all four; the grids are cut to the box in the plan; one Undo puts all four back.
- **Fail:** fewer than 4, the level left out, or more than one Undo needed.

**SI1 negative.** Select two grids. Type: *"Put scope box `<your box>` on plans `<plan 1>` and `<plan 2>`."* (do NOT say grids). Press **Keep**, then read the two grids' Scope Box again.
- **Pass:** 2 views done, 0 datums; the two grids' Scope Box unchanged.
- **Fail:** a selected grid changed by a request about views.

**SI2.** The scratch model needs a mass with a curtain system on one face. Open that curtain system type in Type Properties.
- Type: *"Read curtain system type `<type name>`."* (a read - no Keep box).
- **Pass:** Grid 1 and Grid 2 settings match Type Properties; the answer ends "read by ..." - write down the ids it names; it counts the curtain systems of that type.
- **Negative:** type *"Read curtain wall type `<a curtain wall type>` and curtain system type `<type name>`."* **Pass:** refused for naming both, nothing read.
- **Fail:** a setting that differs from Type Properties, or one type read in silence when two were named. An answer *"CurtainSystemType is not one of them yet"* means an old add-in - run `heron-ready.py` again and restart Revit.

**SI3.** In the scratch model give two doors the same Mark, and one window that same Mark. No other door shares a Mark.
- Type: *"Show the duplicate marks board."* (`revit_model_dashboard board=marks`).
- **Pass:** a *Doors with a Mark another one has* row counting 2, naming the Mark, its ids selecting the two doors; the window not counted with them.
- **Negative:** give the second door a different Mark (Undo is fine) and ask again. **Pass:** that row says *none found*.
- **Fail:** a blank Mark counted, or a door and a window counted as one.

Write each result in its row above: release, model, date, ids. Strike a row only when its positive and negative both held.
