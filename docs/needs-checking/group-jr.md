# Needs checking — Group JR

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-10-28 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads it, so a row here is seen
> exactly as it was seen there.

## Group JR - how many different panel sizes a curtain wall has, within a tolerance: `REPORT_CURTAIN_ELEMENTS` version 2 (2026-10-29)

**Tracked as GitHub issue [#994](https://github.com/Ajmalpshaik/Heron-AI/issues/994) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Reconciled against main 2026-12-03 (R3, a cloud session, no Revit; nothing was run).** `report-curtain-elements` went from version 2 to version 3 on 2026-11-26 and is PROVEN there (Revit 2020, a general case). None of this group's panel-size cases is recorded as run.

Recorded as worth building in [doc 45 §6](../31-research.md) (*"Panel sizes on a
curtain wall, grouped within the modeller's tolerance"*) and in the
facade plan (retired 2026-12-03, WN-35 - its routes are the [`facade`](../../brain/skills/facade.yaml) method's), where it waited for the owner's word because it
widens a PROVEN tool. The owner gave it on 2026-10-29 (*"build the three widenings too"*), knowing the change
makes the proof stale. *"How many different panel sizes does this facade have"* is the fabricator's first
question, and version 1 counted a wall's panels without saying how big any of them was.

**What changed.** [`report-curtain-elements`](../../brain/fragments/report-curtain-elements/fragment.yaml)
version 2 reads each panel's Width and Height as Revit gives them - `CURTAIN_WALL_PANELS_WIDTH` and
`CURTAIN_WALL_PANELS_HEIGHT`, off the element in the cell, never its type and never the grid's spacing - and
groups them within `toleranceMm`, **5 mm when the modeller gives none**, 0 for exact. Each wall's block in the
answer ends with its own sizes; the last line groups every wall handed in together, and `differentPanelSizes`
and `panelSizes` are that answer. A panel whose size Revit does not give is named in `sizesNotRead` with the
reason and is in no size (D-52). An empty cell is in no size and is still counted in `emptyCells`. A door or a
basic wall in a cell is sized like any cell and said - *"(1 of them a door)"*. **Everything version 1 wrote is
still written, in its words and its order**; the new lines are added after it.

**What is done and what is not.** Every member the new code calls was read with `tools/api-surface --members`
on all eight releases on 2026-10-29 - one signature each, 2020 to 2027 - and it compiles for 2020 to 2027
(`tools/check-fragments-compile.py`, the same day, in a cloud session with no Revit). The declared sentence
*"how many different panel sizes are on this curtain wall"* reaches it by identity on the container's backend.
**Nothing has met a Revit.** The card went from PROVEN to DRAFT with this change; version 1's proof is kept on
it as a record and is stale. It is a READ, so `revit_read` still runs it as a DRAFT - this group is what makes
its answer trustworthy, not what lets it run.

**What only a Revit can settle**, each written on the card as an ASSUMPTION:

- **That a curtain panel carries the two values at all**, as the Properties palette shows them (JR1).
- **Whether they are the CELL's size or the glass inside the mullions** (JR6). The rig has no mullions, so
  JR1 to JR5 hold either way.
- **Whether a curtain wall door and a basic wall in a cell carry them** - sized if they do, named in
  `sizesNotRead` if they do not (JR7). Never worked out from the grid either way.

**The rig (JR0) - a scratch project, never a working one.** A new project from Revit 2020's (or 2024's) default
metric template, saved as `%TEMP%\heron-work\group-jr\Heron JR Panel Sizes.rvt`, made by hand - CREATE_WALL is
DRAFT (version 3, Group JG), so no Heron tool draws the walls. The job file
[`tools/jobs/report-curtain-elements-jr-2026-10-29.yaml`](../../tools/jobs/report-curtain-elements-jr-2026-10-29.yaml)
runs JR1 and JR2 (`--dry-run` reads it back and sends nothing); it picks its walls by **Mark**, through
SELECT_BY_PARAMETER_VALUE and SET_SELECTION, both PROVEN. Every line below with `HERON_CLIENT_ID=heron-pc`,
`--session <process id>` when two Revits are connected, and `< /dev/null`.

| # | Run | Look for |
|---|---|---|
| **JR0** | *The rig, by hand.* Duplicate *Curtain Wall: Curtain Wall* as **HERON JR 1500**: Vertical Grid Layout *Fixed Distance*, Spacing *1500*, Justification *Beginning*; Horizontal Grid Layout *None*; every mullion *None*. On Level 1, Unconnected Height 3000, Mark as named: **JR-MIXED**, HERON JR 1500, 0,60000 to 10000,60000; **JR-ONE**, HERON JR 1500, 0,65000 to 9000,65000; **JR-TOL**, *Curtain Wall: Curtain Wall*, 0,70000 to 6003,70000, with ONE vertical grid line added by hand 3000 mm from its start (type the temporary dimension); **JR-OTHER**, *Curtain Wall: Curtain Wall*, 0,72000 to 4000,72000, no grid line; **JR-BASIC**, *Basic Wall: Generic - 200mm*, 0,75000 to 10000,75000. Save | Five walls, each Mark once. JR-MIXED shows six panels 1500 wide and a seventh 1000 wide at its end; JR-TOL two panels. If the template's basic wall is not *Generic - 200mm*, any basic wall will do - its name goes nowhere |
| **JR1** | *The positive - the D-30 positive.* `python tools/batch-prove.py tools/jobs/report-curtain-elements-jr-2026-10-29.yaml --session <pid>`, its positive leg: JR-MIXED, tolerance left out | Binding note: `elements` from the selection (1). Findings, in order: *"1 curtain wall(s): 7 panel cell(s), 0 mullion(s), 0 empty cell(s). 0 of what was handed in was not a curtain wall"*, *"'HERON JR 1500' (id ...):"*, *"7 curtain panel(s)"*, *"no mullions - the grid lines carry none"*, the grid line - **version 1's lines, word for word** - then *"panel sizes, width x height within 5 mm: 2 - 1 at 1000 x 3000 mm, 6 at 1500 x 3000 mm"* and last *"Across the 1 curtain wall(s): 2 different panel size(s) ..."*. **`differentPanelSizes` 2**, `sizesNotRead` empty. **FAIL:** one size, a width other than 1000 and 1500, or a version 1 line changed **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 3.** `report-curtain-elements` moved on since this check was written. |
| **JR2** | *The negative - the D-30 negative.* JR1's negative leg: JR-BASIC, the same request | `curtainWallsFound` 0, **`differentPanelSizes` 0**, `panelSizes` and `sizesNotRead` empty, `notCurtain` *"... is a wall but not a CURTAIN wall"*, and findings the one summary line - no size line, the answer version 1 gave **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 3.** `report-curtain-elements` moved on since this check was written. |
| **JR3** | *All one size.* JR-ONE selected: `python mcp/client/heron_bridge_client.py fragment --in "Heron JR Panel Sizes" report-curtain-elements` | **Exactly one size**: `differentPanelSizes` 1, `panelSizes` *"6 at 1500 x 3000 mm"*. Two sizes is a panel measured or grouped wrong - **FAIL** **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 3.** `report-curtain-elements` moved on since this check was written. |
| **JR4** | *Two walls, and one left out.* JR-MIXED and JR-ONE selected together, JR-OTHER and JR-TOL not; the same line | Each wall's own size line - 2 sizes, then 1 - and across them `differentPanelSizes` 2, `panelSizes` *"1 at 1000 x 3000 mm"*, *"12 at 1500 x 3000 mm"*: a shared size is one size. **FAIL:** a 4000 mm or a 3000/3003 mm size - a wall not handed in was counted **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 3.** `report-curtain-elements` moved on since this check was written. |
| **JR5** | *The tolerance.* JR-TOL selected: the same line, then with `--set toleranceMm=2`, `--set toleranceMm=0`, `--set toleranceMm=-1` | Left out: 1 size, *"2 at 3000-3003 x 3000 mm"*. 2 and 0: 2 sizes, *"1 at 3000 x 3000 mm"*, *"1 at 3003 x 3000 mm"*. -1: no size line, `sizesNotRead` *"a tolerance of -1 mm is not a size - give 0 mm or more; no panel was sized"*, and version 1's lines all still there. RECORD the widths as printed - a line placed at 3000.4 prints 3000.4 **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 3.** `report-curtain-elements` moved on since this check was written. |
| **JR6** | *ASSUMPTION - with mullions.* Duplicate HERON JR 1500 as **HERON JR MULLIONS**, every mullion a rectangular one the template has; draw a 9000 mm wall of it, Mark JR-MULL; select it; the same line | RECORD what Width reads for an inner panel - **1500**, the cell, or less, the glass inside the mullions - and put the answer on the card's `panelSizes` comment. Not a FAIL either way; the card says it is not known **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 3.** `report-curtain-elements` moved on since this check was written. |
| **JR7** | *ASSUMPTION - a door and a basic wall in cells.* On JR-ONE: one panel changed to a curtain wall door (load *Door-Curtain-Wall-Single-Glass* or whichever the library has; write the one used), one to *Basic Wall: Generic - 200mm*; select the wall; the same line; then Ctrl+Z both | For each, RECORD which: in a size with *"(1 of them a door)"* / *"(1 of them a basic wall)"* after it, or named in `sizesNotRead` *"Revit gives it no panel Width or Height"*. Version 1's *"1 cell(s) filled with a BASIC WALL"* line still there. **FAIL:** a size for either that Revit's own Properties do not show **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 3.** `report-curtain-elements` moved on since this check was written. |
| **JR8** | *An empty cell.* On JR-MIXED, unpin and delete one 1500 panel; select the wall; the same line; then Ctrl+Z | `emptyCells` 1 and version 1's *"1 EMPTY cell(s)"* line; the size line ends *"1 empty cell(s) in no size - there is no panel there to measure"* and counts *"5 at 1500 x 3000 mm"*. If Revit will not delete the panel, RECORD that and the row closes **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 3.** `report-curtain-elements` moved on since this check was written. |
| **JR9** | *The second route, by hand.* A Curtain Panel schedule: fields Width, Height, Count; sorted and grouped by Width then Height; *Itemize every instance* off; filtered by the host wall's Mark if the template offers it, else read on JR-MIXED's panels | One row per size, the same counts as JR1 and JR4 at tolerance 0 **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 3.** `report-curtain-elements` moved on since this check was written. |
| ~~**JR10**~~ | *Routing, on the PC's backend.* `heron_lookup` for *"how many different panel sizes are on this curtain wall"*, *"how many different panel sizes does this facade have"*, *"group the curtain panels by size"* | The first reaches REPORT_CURTAIN_ELEMENTS - declared there. The other two are not declared; **record** where they land. On the container's backend on 2026-10-29 the second reached it by ranking, 7 ranks clear, and the third was **a coin toss** with SET_CURTAIN_PANEL_TYPE, a write, second - 0.4 of a rank apart while this card was PROVEN, 0.0 once version 2 made it DRAFT, still first by words. A write answering it here is a finding for the card's routing table, not a reason to declare words the modeller has not said **PASSED 2026-12-04 on the owner's laptop, no Revit - see the note at the end of this file.** |
| ~~**JR11**~~ | Signing, on the owner's word only, after JR1 to JR5. python brain/heron_validate.py draft… — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | The proof block written. |

A row that fails stays open; nothing in a row changes to make it pass.

**What this group does not settle.** A curtain **system**'s panels: the tool reads a curtain wall, and a curtain
system handed in is *"not a wall"* - the [`facade`](../../brain/skills/facade.yaml) method's route B step 4 says
to run it on the system, which version 1 does not do either (recorded, not changed here). The glass area by
orientation is [doc 45 §6](../31-research.md)'s, not this.

**JR10, run 2026-12-04 night, the owner's laptop (Windows 11, Python 3.12.10), no Revit: `tools/score-routing.py --backend lexical` and `heron_lookup` called directly, on a detached worktree of origin/main at 69d25efb5 with a scratch `HERON_KNOWLEDGE`. Since D-203 lexical is the PC's one search, so this is the run these rows owed.** *"how many different panel sizes are on this curtain wall"* reaches `REPORT_CURTAIN_ELEMENTS` by identity. Recorded: *"how many different panel sizes does this facade have"* reaches `REPORT_CURTAIN_ELEMENTS` first by ranking; *"group the curtain panels by size"* reaches `REPORT_CURTAIN_ELEMENTS` first too, `SET_CURTAIN_PANEL_TYPE` second - no write answers either, even with no question flag.

### Ready to run (2026-12-09)

Written 2026-12-09 in a cloud session (J11) with no Revit - **nothing below has been run.** Owed: JR0 to JR9.
`report-curtain-elements` is a READ, PROVEN at version 3 on Revit 2020 - so make the rig in **Revit 2024**: then
JR1 and JR2 are one batch with `--release 2024`, and every other row is a plain read that changes nothing. Every
command with `HERON_CLIENT_ID=heron-pc` and `--session <pid>` when two Revits are open.

- **JR0 - by hand.** The rig as the JR0 row says, in Revit 2024, saved as *Heron JR Panel Sizes*. **Pass:** five
  walls, each Mark once; JR-MIXED shows six 1500 panels and one 1000; JR-TOL two panels.
- **JR1 and JR2 - the batch.** [`tools/jobs/report-curtain-elements-jr-2026-10-29.yaml`](../../tools/jobs/report-curtain-elements-jr-2026-10-29.yaml):
  `python tools/batch-prove.py tools/jobs/report-curtain-elements-jr-2026-10-29.yaml --release 2024 --dry-run`, then with
  `--session <pid>`. Dry run 2026-12-09: *1 job(s): 1 WOULD RUN*. **Pass/fail:** the JR1 and JR2 rows. If the rig is
  in Revit 2020 instead, the batch says ALREADY: select JR-MIXED, then JR-BASIC, and run the JR3 line for each.
- **JR3 to JR8 - a read, by hand.** Select what the row names (by Mark - type it in the Properties filter or ask the
  chat *"select the wall with Mark JR-ONE"*), then
  `python mcp/client/heron_bridge_client.py fragment --in "Heron JR Panel Sizes" report-curtain-elements`
  - JR5 again with `--set toleranceMm=2`, `--set toleranceMm=0`, `--set toleranceMm=-1`. JR6 to JR8 need the change
  the row names made by hand first and **Ctrl+Z after**. **Pass/fail:** each row's *Look for*; JR6 and JR7 are
  findings to write down, not pass or fail.
- **JR9 - by hand, the second route.** A Curtain Panel schedule: Width, Height, Count; sorted and grouped by Width
  then Height; *Itemize every instance* off. **Pass:** one row per size, the same counts as JR1 and JR4 at tolerance
  0. **Fail:** a size or count the read did not give.
