# Needs checking — Group UZ

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-12-28 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group UZ - a tool that refuses says REFUSED, repaired on 2026-12-28 - PARTLY RUN ON REVIT 2024 (2026-12-28)

**Tracked as GitHub issue [#2516](https://github.com/Ajmalpshaik/Heron-AI/issues/2516) since 2026-12-28** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** each was seen in Revit 2024 on 2026-12-28, or found in the code beside one that was, and repaired the same day with no Revit.
**Nothing here is a proof;** what ran since is at the end. What was checked without Revit: the cards compile for Revit 2020 to 2027, and
`tests/test_refusal_declared.py` reads the declarations.

**Where:** a copy of one of Revit's own samples or a new scratch model, **never a real job model**. Revit 2024 first; UZ1 once on 2020.

**How the calls are written:** each line of `values` is one `name=value`. `[ ]` is what to fill in from the model.

| ID | Do this | Pass looks like |
|---|---|---|
| **UZ1** | `revit_change` `CREATE_STAIRS`, `baseLevel=[the lower level]`, `topLevel=[the upper level]`, `stairType=No Such Stair Type`, `shape=straight`, `runWidth=1200`, `area=0,0,0; 6000,0,0; 6000,3000,0; 0,3000,0`, `entrySide=west`, `firstRunSide=centre`, `startOffset=0` ([row 5b-2690](../fragment-issues/row-5b-2690.md)) | **Must refuse:** REFUSED, the loaded stair types named in `refused`, no stair |
| ~~**UZ2**~~ | One wall selected: `revit_change` `EDIT_SLAB_SHAPE`, `mode=reset`, `shapeMm=` empty; then the wall and one floor, and Undo | **Must refuse** the first: REFUSED, *no shape editing* in `refusal`. The second is KEPT, the floor alone edited |
| ~~**UZ3**~~ | `revit_change` `IMPORT_CAD`, `paths=C:\no-such-folder\no-such-drawing.dwg`, `viewName=[a floor plan]`, `placement=` empty, `thisViewOnly=true` | **Must refuse:** REFUSED, *no file* in `refusal`, nothing imported |
| ~~**UZ4**~~ | One wall selected: `revit_change` `SET_DATUM_BUBBLES`, `view=[a floor plan]`, `mode=both` ([row 5b-2691](../fragment-issues/row-5b-2691.md)); then that wall and one grid showing one bubble; then the same again | **Must refuse** the first: REFUSED, the wall named as not a grid or a level. The second is KEPT, `changed` 1, the wall named in `findings`. The third is NOTHING CHANGED, not REFUSED. Undo |
| ~~**UZ5**~~ | One wall selected: `revit_change` `MAXIMIZE_DATUM_EXTENTS` ([row 5b-2692](../fragment-issues/row-5b-2692.md)) | **Must refuse:** REFUSED, the wall named as not a grid or a level |
| ~~**UZ6**~~ | One wall selected: `revit_change` `UNGROUP_ELEMENTS` ([row 5b-2694](../fragment-issues/row-5b-2694.md)); then one placed group, and Undo | **Must refuse** the first: REFUSED. The second is KEPT, `ungrouped` 1 |
| ~~**UZ7**~~ | One concrete column with no rebar selected: `revit_change` `PLACE_COLUMN_REBAR`, `mainBars=10 x [a loaded bar type]`, `barsPerFace=` empty, `ties=none`, `tieHook=none` ([row 5b-2695](../fragment-issues/row-5b-2695.md)); then `mainBars=4 x [that type]`; then the same again | **Must refuse** the first: REFUSED, the layout asked for in `refused`, no rebar. The second is KEPT. **Must refuse** the third: REFUSED, *already holds* |

### Run on Revit 2024, 2026-12-28, on a scratch model, at head 7fc1894f0

| ID | Result |
|---|---|
| UZ1 | Pass on Revit 2024: REFUSED, the four loaded stair types named. **Not run on 2020** |
| UZ2 | Pass: the wall alone REFUSED, *no shape editing*; wall and floor KEPT, the floor alone edited |
| UZ3 | Pass: REFUSED, *no file at* the path given |
| UZ4 | Pass: the wall alone REFUSED, named; wall and grid KEPT, `changed` 1, the wall named; again NOTHING CHANGED, the datum already had its bubbles that way |
| UZ5 | Pass: REFUSED |
| UZ6 | Pass: the wall REFUSED; one group KEPT, `ungrouped` 1 |
| UZ7 | Pass: 10 bars REFUSED, *need a layout*; 4 x 25M KEPT; again REFUSED, *already holds 2 rebar set(s)* |

Also REFUSED in the same run: `DUPLICATE_TYPE` with a name in use, `PLACE_BEAM_REBAR` on a wall, `ORDER_ELEMENTS_BY_POSITION` with
`order=sideways`, and `FIND_PURGEABLE_ELEMENTS` with a category there is not.

**Not run:** UZ1 on Revit 2020, `PLACE_AREA_REINFORCEMENT`, `PLACE_FOOTING_REBAR` and `ACTIVATE_DOCUMENT`.

### Later run on Revit 2024, 2026-12-28, fifteenth batch (at `cf2bfcea5`)

Of what that run left: `ACTIVATE_DOCUMENT` with a file that is not there REFUSED, *no file*. `PLACE_AREA_REINFORCEMENT`: a
wall and a floor that are not structural REFUSED with the reason; a direction in the wrong words REFUSED, naming *x*, *y* or an
angle for a slab and *horizontal* or *vertical* for a wall; a concrete floor with 3 layers KEPT, and a wall KEPT with the bad host
named beside it. No pass or fail of a row above changes. **Still not run:** UZ1 on Revit 2020 and the footing's refusal.

### Struck, 2026-12-28, sixteenth batch

UZ2 to UZ7 passed on Revit 2024 (the table of the first run above) and are struck. UZ1 stays open: it is not run on Revit 2020.
