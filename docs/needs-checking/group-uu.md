# Needs checking — Group UU

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-12-28 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group UU - what was not done is told as not done, with the real reason, repaired on 2026-12-28 - NOT RUN

**Why:** each of these was seen in Revit 2024 on 2026-12-28 and repaired the same day with no Revit. **Nothing here has run, and
nothing here is a proof.**

**Where:** a copy of one of Revit's own samples, or a new scratch model; **never a real job model.** Revit 2024 first.

**How the calls are written:** each line of `values` is one `name=value`. `[ ]` is what to fill in from the model.

| ID | Do this | Pass looks like |
|---|---|---|
| | *SET_CROP_BOX_SETTINGS version 3 and SET_VIEW_CROP version 5* ([row 5b-2570](../fragment-issues/row-5b-2570.md)) | |
| **UU1** | `revit_change` `SET_CROP_BOX_SETTINGS`, `views=[a drafting view]`, `cropActive=on`; then a legend; then the drafting view, a floor plan, a section and a 3D view together, and Undo | **Must refuse** the first two: REFUSED, the view named with *has no crop of its own*, nothing modified. The last is KEPT with `changed` 3 and the drafting view alone in `refused` |
| **UU2** | A few lines of a drafting view selected: `revit_change` `SET_VIEW_CROP`, `view=[that view]`, `marginMm=100`; then no selection and `corners=0,0,0; 3000,0,0; 3000,2000,0; 0,2000,0`. Then two walls of a plan with `view=[the plan]`, `marginMm=500`, and Undo | **Must refuse** the first two: REFUSED, *has no crop region to set - it is drawn on paper, not cut from the model*. The last crops the plan round the walls, as version 4 did |
