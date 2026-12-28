# Needs checking — Group VL

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-12-28 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group VL - rebar hooks at both ends, and round columns, repaired on 2026-12-28 - PARTLY RUN ON REVIT 2024 (2026-12-28)

**Tracked as GitHub issue [#2593](https://github.com/Ajmalpshaik/Heron-AI/issues/2593) since 2026-12-28** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** the hook side and the two round hoops were measured in Revit 2024 on 2026-12-28; the three cards were repaired the same day.
**Nothing here is a proof.** What was checked without Revit: the cards compile for Revit 2020, 2024, 2026 and 2027.

**Where:** a new scratch model from a structural template (rebar shapes loaded), or a copy of one of Revit's own samples, **never a
real job model**. Every host starts with no rebar; Undo between two runs on the same one. Revit 2024 first.

**How the calls are written:** each line of `values` is one `name=value`. `[ ]` is what to fill in from the model. Read the hooks in
a plan or a section at Detail Level Fine, not from the answer alone.

| ID | Do this | Pass looks like |
|---|---|---|
| **VL1** | A rectangular concrete column selected: `revit_change` `PLACE_COLUMN_REBAR`, `mainBars=4 x [a 16 mm bar type]`, `ties=[a 10 mm bar type] @ 200`, `tieHook=[a stirrup/tie hook]`, `cover=40` ([row 5b-2850](../fragment-issues/row-5b-2850.md)) | KEPT. BOTH hook ends of the tie stand inside it. *Hooks read back in 1 set(s): every one turns into the concrete*, with no *made again on the other side* |
| **VL2** | A straight 300 x 600 concrete beam: `PLACE_BEAM_REBAR`, `bottomBars=3 x [16 mm]`, `topBars=2 x [16 mm]`, `stirrups=[10 mm] @ 200`, `stirrupHook=[a stirrup/tie hook]`, `barHook=[a standard hook]`, `cover=40` | KEPT. Both stirrup hooks inside the beam (the start one stood 38 mm outside before); the bottom bars' hooks up and the top bars' down at BOTH ends; *read back in 3 set(s): every one turns into the concrete*, nothing named as not read back |
| **VL3** | A pad footing deep enough for the hook: `PLACE_FOOTING_REBAR`, all four layers, `outerLayer=length`, `barHook=[a standard hook]`, `cover=75` | KEPT. Bottom hooks up, top hooks down, at BOTH ends of each bar; 4 sets read back |
| **VL4** | A 300 mm and a 450 mm round concrete column, one at a time: `PLACE_COLUMN_REBAR`, `mainBars=6 x [16 mm]` then `8 x`, `ties=[10 mm] @ 300` then `@ 200`, `tieHook=none`, `cover=40` ([row 5b-2851](../fragment-issues/row-5b-2851.md)) | KEPT, the bars round the circle and the ties; *no hooks, as asked* and *they are not lapped* in the answer. `REPORT_HOST_REBAR` reads the same counts |
| **VL5** | The same two columns with `tieHook=[a stirrup/tie hook]` | KEPT, both hook ends turned into the core |
| **VL6** | The 300 mm round column alone: `mainBars=6 x [16 mm]`, `ties=[a bar type whose bend is wider than the hoop, 36 mm or so] @ 200`, `tieHook=none`, `cover=40`; count the rebar shapes in the model before and after ([row 5b-2853](../fragment-issues/row-5b-2853.md)) | **Must refuse:** REFUSED, the hoop *tighter than the tie bar type's bend*, *nothing is left in it*. No bar in the column, the same number of rebar shapes, and nothing said of ties without hooks ([row 5b-2852](../fragment-issues/row-5b-2852.md)) |
| **VL7** | VL6's call on that column and a larger one that can take the ties, together | KEPT: the larger one reinforced, the small one named and empty |

### Run on Revit 2024, 2026-12-28, on a scratch model, at head 9befe321c

The hook ends were measured apart from the tool, with Revit's own centre lines of each bar.

| ID | Result |
|---|---|
| VL1 | Pass, a 300 x 450 column, a 135 degree tie hook: both hook ends inside, nothing made again |
| VL2 | **The steel passes, the answer did not.** Both stirrup hooks inside, bottom hooks up and top hooks down at both ends; but the answer said the top bars' two hooks could not be read back. Revit had moved those bars 12 mm down to the stirrup, and the tool looked within 5 mm. **Mended after this run** in all three cards: 50 mm or two bar diameters, the nearest line that runs the same way. **Owed: VL2 again** |
| VL3 | Pass, a 2400 x 1800 x 450 footing, 90 degree hooks: 4 sets, bottom hooks up, top hooks down, both ends, all read back |
| VL4 | Pass, both columns: the ring said not to be lapped, *no hooks, as asked* said |
| VL5 | Pass, both columns: hook ends inside at both ends |
| VL6 | Pass: REFUSED, *a 184.2 mm hoop is tighter than the tie bar type's bend - nothing is left in it*, no change counted |
| VL7 | **Not run.** The good column alone passes |

**Owed on Revit 2024:** VL2's answer after the mend, and VL7.

**Owed on Revit 2020:** VL1, VL4 and VL5. Revit 2020 refused the round hoop made of two half circles in 77 round columns
([rows 5b-1329 and 5b-1644](../fragment-issues/row-5b-1644.md)); the one ring has not been tried there. The card tries the two halves
after the one ring, so write down which one it took.

**Owed on Revit 2026 or later:** VL1, VL2 and VL5. The side is given another way from 2026 on and only 2024 was measured. *Made again
on the other side* in an answer means that the 2024 rule does not hold there: the bars are right, and the release is written down.
