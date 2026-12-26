# Needs checking — Group AR

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-09-25 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group AR - a curtain wall's grid and mullions: set on the type, read back off the wall (2026-09-25)

**Tracked as GitHub issue [#994](https://github.com/Ajmalpshaik/Heron-AI/issues/994) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Reconciled against main 2026-12-03 (R3, a cloud session, no Revit; nothing was run).** `set-curtain-wall-grid` and `set-curtain-wall-mullions` were signed PROVEN on 2026-10-07 and 2026-10-19; `set-curtain-wall-mullions` was merged into `set-curtain-wall-grid` on 2026-11-01 (commit d0d7ca68, #777) and `set-curtain-wall-grid` is PROVEN at version 4 (2026-11-02, Snowdon Towers Sample Architectural, Revit 2024). AR1 and AR2 are struck on those signatures. The rest ask cards that moved on.

**The owner's PC, Revit 2024 first, on a TEST COPY of `test projject` - never his own design.** Built
on 2026-09-25 as the owner's first pick from what [31 research](../31-research.md) §5 found
missing:

- [`set-curtain-wall-grid`](../../brain/fragments/set-curtain-wall-grid/fragment.yaml) - `SET_CURTAIN_WALL_GRID`, FRG-ELE-072
- [`set-curtain-wall-mullions`](../../brain/fragments/set-curtain-wall-mullions/fragment.yaml) - `SET_CURTAIN_WALL_MULLIONS`, FRG-ELE-073
- [`report-curtain-wall-type`](../../brain/fragments/report-curtain-wall-type/fragment.yaml) - `REPORT_CURTAIN_WALL_TYPE`, FRG-ELE-074, the reader - it exists because the two writers were winning the QUESTIONS about a curtain wall's grid, and a question must not land on a write
- [`curtain-wall`](../../brain/skills/curtain-wall.yaml) - the skill, the order that changes one wall and leaves the rest of its type alone

**What is already known, and it is NOT a proof.** All three compile on all eight releases, 2020 to 2027
(`tools/check-fragments-compile.py`, 2026-09-25). Each reaches its settings by Revit's own parameter id -
`SPACING_LAYOUT_*`, `SPACING_LENGTH_*`, `AUTO_MULLION_*` - because every one of those settings shares its
display name with another ([row 5b-203](../FRAGMENT-ISSUES.md#)). Each job file's `--dry-run` says
WOULD RUN. **None of it has met a model.**

**The arrangement is built by each job, not found, and rolled back:** a 9000 x 3000 mm wall of `Curtain
Wall: Curtain Wall 1` drawn 60 m north of the origin, its type copied, the wall moved onto the copy, and
the new fragment run on the copy. **Check first** that `Curtain Wall 1` and `Rectangular Mullion: 50 x
150mm` exist in the test copy - AR3's refusal prints every mullion type the model has.

| # | Check | Expected |
|---|---|---|
| ~~**AR1**~~ | `python tools/batch-prove.py tools/jobs/set-curtain-wall-grid-test-projject-2026-09-24.yaml --dry-run --session <pid>`, then the same without `--dry-run` | **Positive:** `applied` 4 and `differs` empty - vertical fixed distance 1500, horizontal minimum spacing 800 - and `measured` naming one wall that had 0 grid lines each way and now has **5 vertical and 2 horizontal**. **Negative:** the same request on `Basic Wall: Generic - 200mm`, refused by name, nothing changed. **Record three things the reference could not settle:** which of Revit's U and V line sets the vertical lines came from; whether `Number`, `Justification`, `Angle` and `Offset` sit on the type or on the wall; and that the minimum-spacing layout, read off the assemblies as the value 5, reads back as Minimum Spacing **PASSED - matched 2026-12-03 (R3, a cloud session, no Revit) to the result already recorded; nothing was run again.** `set-curtain-wall-grid` was signed PROVEN (2026-10-07, commit 75a22ed5) on the run this item asks; it has since moved to version 4 and is PROVEN there. |
| ~~**AR2**~~ | `tools/jobs/archive/set-curtain-wall-mullions-test-projject-2026-09-24.yaml`, the same way | **Positive:** `applied` 4 - the four border positions, `Rectangular Mullion: 50 x 150mm` - and `measured` finding 4 mullions on the wall, one on each edge. **Negative:** the basic wall type, refused, nothing changed **PASSED - matched 2026-12-03 (R3, a cloud session, no Revit) to the result already recorded; nothing was run again.** `set-curtain-wall-mullions` was signed PROVEN (2026-10-19, commit 73408ddf) on the run this item asks; it was merged into `set-curtain-wall-grid` on 2026-11-01. |
| **AR3** | `tools/jobs/ar-ready-revit2020-2026-12-09.yaml --release 2020` (the 2026-09-24 file names the retired `set-curtain-wall-mullions`) | **Negative:** `HERON NO SUCH MULLION` refused, and the refusal lists every mullion type this model has - write that list down, it settles AR2's arrangement **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 4 of `set-curtain-wall-grid`.** `set-curtain-wall-mullions` (retired into `set-curtain-wall-grid`) moved on since this check was written. Run the unknown-name case on the live card. |
| **AR4** | `tools/jobs/report-curtain-wall-type-test-projject-2026-09-24.yaml`, and then, by hand, the reader on an existing type such as `Curtain Wall: Storefront` with Type Properties open beside it | **Positive:** the grid writer's arrangement read back - vertical Fixed Distance at 1500 mm, horizontal Minimum Spacing at 800 mm, `gridsLaidOut` 2. **Negative:** the basic wall type, refused. **By hand:** every value the reader prints for Storefront matches Type Properties, each mullion by its full name **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 2.** `report-curtain-wall-type` moved on since this check was written. PROVEN at version 2 (proof 2026-11-24, Night Rig 1124, Revit 2024); the reader on an existing type was not part of a recorded proof. |
| **AR5** | In a chat, *"draw a curtain wall between these points"* with a curtain wall type named | It reaches `CREATE_WALL`, and what it draws is a curtain wall - select it and it has a grid to edit. `CREATE_WALL` has no code for curtain walls and was proved on a basic wall; AR1's setup is the first time it draws a curtain one **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 3.** `create-wall` moved on since this check was written. PROVEN at version 3 (2026-11-01); the chat request was not run on it. |
| **AR6** | Read `REPORT_CURTAIN_ELEMENTS` on AR1's wall before the rollback, or on a copy of the arrangement applied and then undone | Its vertical and horizontal line counts match AR1's `measured`. It reports Revit's V lines as vertical and U lines as horizontal; **if AR1 found the opposite, `REPORT_CURTAIN_ELEMENTS` owes a row** **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 3.** `report-curtain-elements` moved on since this check was written. PROVEN at version 3 (2026-11-26, Revit 2020); the line counts against AR1 were not read. |
| **AR7** | The `curtain-wall` skill in one chat, on a scratch copy: *"draw a 9000 mm curtain wall of Curtain Wall 1 on Level 1, give just this wall a vertical grid every 1500 and 50 x 150 border mullions"* - with another wall of Curtain Wall 1 already placed | The host reads the type first, sees two walls use it, copies the type and moves the new wall onto the copy before changing anything, and the OTHER wall ends with no grid and no mullions. Record every place the host strays from the skill's order |
| **AR8** | AR1 and AR2 on **Revit 2020** | The same answers - one path on every release |

**Not in this group, because not built:** a fixed NUMBER of divisions, which is each wall's own count and
not the type's; one grid line placed, moved or removed by hand; the panel type; curtain SYSTEMS, whose
type is a different class.

### Ready to run (2026-12-09)

Written 2026-12-09 in a cloud session (J11) with no Revit - **nothing below has been run.** Every command with
`HERON_CLIENT_ID=heron-pc` set and `--session <pid>` when two Revits are open; a scratch copy only. Owed: AR3 to AR8.
`set-curtain-wall-mullions` is retired into `set-curtain-wall-grid` (PROVEN version 4, Revit 2024), so the
older AR job files that name it are refused; AR3 and AR8 run through one new file instead.

- **AR8 and AR3 - Revit 2020, one batch.** [`tools/jobs/ar-ready-revit2020-2026-12-09.yaml`](../../tools/jobs/ar-ready-revit2020-2026-12-09.yaml).
  First type the Revit 2020 scratch project's title into its `in:` line (its `# OWNER:` note says what it must hold). Then
  `python tools/batch-prove.py tools/jobs/ar-ready-revit2020-2026-12-09.yaml --release 2020 --dry-run`, then the
  same with `--session <pid>` in place of `--dry-run`. **Pass:** the positive measures 5 vertical and 2 horizontal
  grid lines and a mullion on each of the four edges, as AR1 and AR2 read on 2024; the negative is refused *"No
  mullion type called 'HERON NO SUCH MULLION'"* with the model's mullion types listed - copy that list onto AR3.
  **Fail:** any count or word unlike AR1/AR2, or anything changed by the negative.
- **AR4 - by hand, a look in Revit.** In the 2024 test copy, select nothing and type in the chat: *"what are the
  grid and mullion settings of the curtain wall type Storefront"*. Open Edit Type on *Curtain Wall: Storefront*
  beside it. **Pass:** every layout, spacing and mullion the answer names matches Type Properties, each mullion
  by its full *Family: Type* name. **Fail:** one value different, or a mullion named only by its type.
- **AR5 - chat.** Ask to Keep **on**. Type: *"draw a 9000 mm curtain wall of type Curtain Wall: Curtain Wall 1 on
  Level 1 from 0,60000 to 9000,60000"*. **Pass:** Revit asks Keep or Discard; after Keep, select the wall - its
  Properties say Curtain Wall 1 and Edit Type shows the curtain grid settings. **Fail:** a basic wall drawn, or
  a refusal. Then one Ctrl+Z.
- **AR6 - chat, before the Ctrl+Z.** On AR1's arrangement kept by hand (the wall drawn, its type copied, the grid
  of AR1 set in Type Properties), select the wall and type: *"how many grid lines and panels are on this curtain
  wall"*. **Pass:** 5 vertical and 2 horizontal lines, as AR1's `measured`. **Fail:** the counts swapped - then
  `REPORT_CURTAIN_ELEMENTS` owes a row, as the AR6 row says. Ctrl+Z afterwards.
- **AR7 - chat, the skill.** One other wall of Curtain Wall 1 already placed. Type the row's sentence:
  *"draw a 9000 mm curtain wall of Curtain Wall 1 on Level 1, give just this wall a vertical grid every 1500 and
  50 x 150 border mullions"*. Watch the order. **Pass:** the host reads the type, sees two walls use it, copies the
  type and puts the new wall on the copy before changing anything; the OTHER wall ends with no grid and no
  mullions. **Fail:** the shared type changed. Write down every step the host took out of the skill's order.
