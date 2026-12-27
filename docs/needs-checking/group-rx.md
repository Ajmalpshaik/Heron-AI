# Needs checking — Group RX

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group RX - MOVE_ANNOTATION version 4: a model element refused, naming MOVE_ELEMENTS - DRAFT until proved (2026-12-03)

**Tracked as GitHub issue [#904](https://github.com/Ajmalpshaik/Heron-AI/issues/904) since 2026-12-03** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Written back 2026-12-27, read on the card files - nothing was run in Revit.** Today: `move-annotation`
PROVEN, version 4; `move-elements` DRAFT, version 11. Where this page gives a card named here another status
or version, that was true when it was written. No check is struck by this: a card's proof is one recorded
run, and each row asks its own.

**Why:** [row 5b-2026](../fragment-issues/row-5b-2026.md), the owner's answer on issue [#917](https://github.com/Ajmalpshaik/Heron-AI/issues/917) (Ajmal PS, 2026-12-03:
*"Refuse model elements and name Move Elements. The tool's name and purpose say annotation."*). On 2026-11-24,
Revit 2024, Snowdon Towers Sample Architectural, [`MOVE_ANNOTATION`](../../brain/fragments/move-annotation/fragment.yaml)
handed the furniture of `FloorPlan: L2` with target `1000,0,0` answered *moved 61 item(s)*. Version 4 refuses
the whole call, before anything moves, when any element handed in is in a model category and not drawn in one
view, naming each in `modelElements` and naming `MOVE_ELEMENTS`; a detail item is still moved. The card was
PROVEN at version 3 (2026-11-26, Night Rig 1126, Revit 2020); its C# moved, so it is DRAFT until this group is
run and signed (D-30).

**What is done and what is not.** Compiles for 2020 to 2027 (`tools/check-fragments-compile.py`, 2026-12-03);
held without Revit by [`tests/test_issue_917_answers.py`](../../tests/test_issue_917_answers.py). **Never run in
Revit.** Whether a detail item reads as drawn in one view, as expected, is part of RX4.

**Where:** Revit 2020 (where version 3 was proved), the add-in from `main` once this merges. A **scratch copy** of
a project with furniture, one text note and one tag in a floor plan. Every run rolled back.

| ID | Do this | Pass looks like |
|---|---|---|
| **RX1** | **Negative, first - the run of row 5b-2026.** `filter-elements-by-category` Furniture, `inViewOnly` the plan, then `set-selection`; `MOVE_ANNOTATION` target 1000,0,0, arrange left out | Refused before anything moves: `moved` empty, every piece in `modelElements`, a finding naming MOVE_ELEMENTS and *"NOTHING WAS MOVED"*; the furniture where it was. Version 3's answer was *moved 61* |
| **RX2** | **Positive.** The one text note, target 1000,0,0 - version 3's own kind of positive | moved 1, `modelElements` empty, the note's text read back at the target |
| **RX3** | **Negative - mixed.** The text note and one piece of furniture in one call, target 1000,0,0 | Refused: the furniture alone in `modelElements`, the text note NOT moved either |
| **RX4** | One detail item (a detail component placed in the plan), target 1000,0,0 | Moved, not refused - a detail item is drawn in one view. Refused means the view-specific test is too narrow: write down its category and a new row |
