# Needs checking — Group JJ

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-10-28 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads it, so a row here is seen
> exactly as it was seen there.

## Group JJ - one curtain wall's own grid lines, added by position or in equal panels: `ADD_CURTAIN_GRID_LINES` version 1 (2026-10-28)

**Tracked as GitHub issue [#994](https://github.com/Ajmalpshaik/Heron-AI/issues/994) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

A new card, [`add-curtain-grid-lines`](../../brain/fragments/add-curtain-grid-lines/fragment.yaml) (FRG-ELE-129),
written in a cloud session for the modeller's *"divide this curtain wall into six panels"*, *"add a grid line
at 1200 from the bottom of this curtain wall"*, *"add vertical grid lines at 900 and 2700 on just this
wall"*, *"split this curtain wall into 4 equal bays with mullions"* and *"add a transom at 1100"*. Until it,
[`set-curtain-wall-grid`](../../brain/fragments/set-curtain-wall-grid/fragment.yaml)'s routing table sent the
first and *"add a grid line here"* to **NOT HERE, and nothing does yet**: that card changes a TYPE's layout and
refuses Fixed Number, because the count is each wall's own. This one adds lines to the selected wall's own
curtain grid (`CurtainGrid.AddGridLine`), optionally with mullions of a named type
(`CurtainGridLine.AddMullions`), and writes nothing on the type.

**What is done and what is not.** Every member it calls was read off all eight releases' reference
assemblies with `tools/api-surface` on 2026-10-28, one signature each, and it compiles for 2020 to 2027
(`tools/check-fragments-compile.py`, 2026-10-28, in the cloud). Its five sentences reach it by identity on
this container's backend. **Nothing has met a Revit.** `revit_change` refuses it until JJ10 is signed.

**What only a Revit can settle**, each written on the card as an ASSUMPTION or a measured choice:

- **Which of Revit's U and V sets runs vertical on a wall.** The card takes it from the wall's own lines;
  on a wall with none, from the one recorded measurement (SET_CURTAIN_WALL_GRID's proof, Project2, Revit
  2024: a wall's vertical lines came back in Revit's V set). Every new line is then measured, and one that
  runs the other way stops the call with nothing kept. JJ1 records the set on a release with no line to
  read from.
- **What a later change to the type's own grid does to lines added here** - kept, moved or dropped (JJ6).
- **Whether Revit puts the wall type's own interior mullions on a line added by hand** (JJ7).
- **That the point each line is put through is accepted** - on the grid's own plane, measured off the wall's
  curtain cells, in the middle of the widest gap between the lines already there the other way.

**The rig (JJ0).** A new project, saved as `%TEMP%\heron-work\group-jj\Heron JJ Curtain Grid.rvt` - a kept run
through the chat needs a saved model. The batch proof draws its own wall inside the rolled-back group;
the rig also holds two walls drawn by hand for the rows that need a wall already there.
[`tools/jobs/add-curtain-grid-lines.yaml`](../../tools/jobs/add-curtain-grid-lines.yaml) runs JJ1 and JJ2
(`--dry-run` reads it back and sends nothing). Every line below with `HERON_CLIENT_ID=heron-pc`, `--session
<process id>` when two Revits are connected, and nothing selected unless the row says so.

| # | Run | Look for |
|---|---|---|
| **JJ0** | *The rig, by hand.* New project; *Level 1*; REPORT_CURTAIN_WALL_TYPE on *Curtain Wall: Curtain Wall*; SELECT_TYPES on Walls for *Basic Wall: Generic - 200mm* and on Curtain Wall Mullions for a rectangular mullion type. Then, kept: Duplicate *Curtain Wall* as **HERON JJ 1500**, Vertical Grid Layout Fixed Distance, Spacing 1500; draw one 9000 x 3000 mm wall of it from 0,70000 to 9000,70000 on Level 1; draw one 9000 x 3000 mm wall of *Curtain Wall: Curtain Wall* from 0,80000 to 9000,80000 (**W1**) a second beside it from 0,85000 to 9000,85000 (**W2**), and one *Basic Wall: Generic - 200mm* from 0,90000 to 9000,90000 (**B1**). Save | Both layouts of *Curtain Wall: Curtain Wall* **None**; the basic and the mullion type exist (their names go into the job file and the cases if they differ); the line 0,60000 to 9000,60000 empty; saved |
| ~~**JJ1**~~ | *The positive - the D-30 positive.* `python tools/batch-prove.py tools/jobs/add-curtain-grid-lines.yaml --session <pid>`, its positive leg - CREATE_WALL draws a 9000 x 3000 wall of *Curtain Wall: Curtain Wall*, then `direction=vertical`, `positions=equal 6`, rolled back | Binding note *"elements from create-wall as 'created' (1)"*. **`added` 5**, `mullionsAdded` 0, `skipped` and `notCurtain` empty; `readBack` *"9000 mm long and 3000 mm high"*, vertical grid lines 0 before and 5 now, *"Vertical lines now at 1500, 3000, 4500, 6000, 7500 mm from its start"*, panels 1 before and 6 now, the flag *"from the one recorded measurement"*. **RECORD** which of Revit's U and V sets the five are in. **FAIL:** a line measured at another position. A refusal *"Revit made the line asked for at 1500 mm vertical in its V set ... and it runs horizontal"* is the recorded set not holding on this release - a finding about Revit, recorded, and nothing was kept **PASSED - matched 2026-12-03 (R3, a cloud session, no Revit) to the result already recorded; nothing was run again.** `add-curtain-grid-lines` is PROVEN at version 1 and has not moved (proof 2026-11-02, P1102 MEP, Revit 2020, rolled back): grid lines added to a curtain wall. It is the card's own D-30 positive, not the 9000 x 3000 wall of the job file. |
| ~~**JJ2**~~ | *The negative - the D-30 negative.* JJ1's negative leg: the same request on a *Basic Wall: Generic - 200mm* drawn on the same line | `added` 0, `readBack` empty; `notCurtain` names the wall *"is a basic wall, not a curtain wall - it has no grid"*; `refused` begins *"Nothing given is a curtain wall"* **PASSED - matched 2026-12-03 (R3, a cloud session, no Revit) to the result already recorded; nothing was run again.** Same proof: its negative case recorded, nothing added; the card's D-30 negative, not the *Basic Wall: Generic - 200mm* of this item. |
| **JJ3** | *The other cases, rolled back.* `python mcp/client/heron_bridge_client.py validate add-curtain-grid-lines --in "Heron JJ Curtain Grid" --write --setup create-wall` with JJ1's wall values and, one run each: `direction=horizontal positions=1100 mullionType=<the rig's rectangular mullion type>`; `direction=vertical "positions=900, 2700"`; `positions=1.2`; `direction=diagonal`; `positions=1200mm`; `"mullionType=Rectangular Mullion: ZZZ No Such Size"` | As [`cases.yaml`](../../brain/fragments/add-curtain-grid-lines/tests/cases.yaml) says, each: 1 line at 1100 from the base and `mullionsAdded` 1 (or the JJ7 finding); 2 lines at 900 and 2700; then four refusals, each *"Nothing was changed"*, the last WITH the mullion types the rig has |
| **JJ4** | *A wall whose type already places lines.* The **HERON JJ 1500** wall selected; `validate ... --write` with `direction=vertical "positions=750, 1500"`; then `positions=equal 4`; then `positions=equal 6` | First: `added` 1, `skipped` *"1500 mm - the wall already has a vertical line there, at 1500 mm"*, the flag *"measured on this wall"*. Second: refused, naming 1500, 3000, 6000 and 7500 as not on the quarters, *"8 panels, not 4"*. Third: `skipped` 5, `added` 0. HERON JJ 1500's Type Properties still Fixed Distance 1500 after each |
| **JJ5** | *The kept run, on the owner's yes only.* **W1** selected, the rig saved, a view showing W1 in front: in the chat with *Ask to Keep* ON, `add-curtain-grid-lines` with `direction=vertical`, `positions=equal 6` (`revit_change`); the owner chooses Keep or Discard | Kept: W1 shows five vertical lines in six equal panels; **W2** - REPORT_CURTAIN_ELEMENTS before and after - unchanged; one Ctrl+Z takes it back. Its negative half is the proving session's: `validate add-curtain-grid-lines --write --kept ...` with **B1** selected and the same request, rolled back - `added` 0, B1 named in `notCurtain` |
| **JJ6** | *ASSUMPTION - a type change afterwards.* After JJ5 is kept: Edit Type on W1, Vertical Grid Layout Fixed Distance 2000, OK; look at W1; then Ctrl+Z | Whether the five lines added to W1 stay, move or go when the type's own grid changes - **not known**; recorded as a finding on the card |
| **JJ7** | *ASSUMPTION - the type's interior mullions.* Duplicate *Curtain Wall* as **HERON JJ MULLIONS**, Horizontal Mullions Interior Type the rig's rectangular mullion, layouts None; draw one wall of it; select it; `validate ... --write` with `direction=horizontal positions=1100` and no mullion type | `readBack`'s mullions before and after: whether Revit put the type's interior mullion on the new line - **not known**. Then with `mullionType` named: `mullionsAdded` 1, or the finding *"Revit had already put mullions on 1 of the new lines"* |
| **JJ8** | *Revit 2024* (or 2020, whichever JJ1 was not). JJ0 to JJ2 on that release, JJ1 with `--release <year>` once the first release is signed | The same answers, and the same U-or-V set or a recorded difference |
| ~~**JJ9**~~ | *Routing, on the PC's backend.* `heron_lookup` for each of the five sentences; *"add a grid line"*; *"how many grid lines are in this curtain wall"*; *"where are the grid lines on this curtain wall"* | The five reach ADD_CURTAIN_GRID_LINES; *"add a grid line"* reaches CREATE_GRID; the count question reaches REPORT_CURTAIN_ELEMENTS (declared there 2026-10-28). The last one **reached this card on the container's backend** - no READ says where a wall's grid lines sit; record what the trained model answers **PASSED 2026-12-04 on the owner's laptop, no Revit - see the note at the end of this file.** |
| ~~**JJ10**~~ | The signature, on the owner's word only, after JJ0 to JJ5 — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | `python brain/heron_validate.py accept add-curtain-grid-lines --by "Ajmal PS"` and… |

A row that fails stays open; nothing in a row changes to make it pass.

**JJ9, run 2026-12-04 night, the owner's laptop (Windows 11, Python 3.12.10), no Revit: `tools/score-routing.py --backend lexical` and `heron_lookup` called directly, on a detached worktree of origin/main at 69d25efb5 with a scratch `HERON_KNOWLEDGE`. Since D-203 lexical is the PC's one search, so this is the run these rows owed - PASSED, one name moved.** The five declared sentences reach `ADD_CURTAIN_GRID_LINES` by identity; the count question reaches `REPORT_CURTAIN_ELEMENTS` by identity. *"add a grid line"* reaches `CREATE_GRIDS` - `CREATE_GRID` is DEPRECATED, superseded-by `CREATE_GRIDS`, so that is the row's want under its current name. *"where are the grid lines on this curtain wall"*: asked with no question flag it lands on `EDIT_CURTAIN_GRID_SEGMENTS` (a write; it no longer lands on this card); with `question=true`, as the host asks a question, on `REPORT_CURTAIN_ELEMENTS` (PROVEN, READ), 2.0 ranks clear.

### Ready to run (2026-12-09)

Written 2026-12-09 in a cloud session (J11) with no Revit - **nothing below has been run.** Owed: JJ0, JJ3 to JJ8.
`add-curtain-grid-lines` is PROVEN at version 1 on Revit 2020 (P1102 MEP) and has not moved. `try-once` refuses a
PROVEN card, so JJ5's kept run goes through the chat with **Ask to Keep on**. Every command with
`HERON_CLIENT_ID=heron-pc` and `--session <pid>` when two Revits are open.

- **JJ0 - by hand.** The rig as the JJ0 row says, saved as *Heron JJ Curtain Grid*. Write the rectangular mullion
  type's full name here - JJ3 and JJ7 use it.
- **JJ3 - rolled back, by hand.** Nothing selected. Run the row's `validate` line with `--out "%TEMP%\heron-work\group-jj\jj3.json"`
  and JJ1's wall values (`--set "level=Level 1" --set "wallType=Curtain Wall: Curtain Wall" --set "points=0,60000,0; 9000,60000,0" --set height=3000 --set structural=false`),
  once per case the row lists. **Pass:** as [`cases.yaml`](../../brain/fragments/add-curtain-grid-lines/tests/cases.yaml)
  says - 1 line at 1100 with `mullionsAdded` 1; 2 lines at 900 and 2700; four refusals, each *Nothing was changed*,
  the last listing the rig's mullion types. **Fail:** a line at another place, or a change kept.
- **JJ4 - rolled back.** The *HERON JJ 1500* wall selected; `validate --in "Heron JJ Curtain Grid" --write --out "%TEMP%\heron-work\group-jj\jj4.json" --set direction=vertical --set "positions=750, 1500" add-curtain-grid-lines`,
  then `positions=equal 4`, then `positions=equal 6`. **Pass:** the row's three answers, and Edit Type on HERON JJ
  1500 still Fixed Distance 1500 after each.
- **JJ5 - chat, Keep box.** Ask to Keep **on**. Select **W1**, a view showing it in front. Type: *"divide this
  curtain wall into six panels"*. **Look at:** five vertical lines, six equal panels. **Pass:** Keep; **W2** unchanged
  (ask *"how many grid lines are on curtain wall W2"* before and after); one Ctrl+Z takes it back. **Fail:** W2
  changed, or the type's grid changed.
- **JJ6 - by hand, after JJ5 is kept.** Edit Type on W1, Vertical Grid Layout Fixed Distance 2000, OK. **Look at:**
  do W1's five added lines stay, move or go? Write which. Then Ctrl+Z. No pass or fail - it is a finding.
- **JJ7 - rolled back.** Make HERON JJ MULLIONS and its wall by hand as the row says; select the wall;
  `validate --in "Heron JJ Curtain Grid" --write --out "%TEMP%\heron-work\group-jj\jj7.json" --set direction=horizontal --set positions=1100 add-curtain-grid-lines`,
  then again with `--set "mullionType=<JJ0's mullion type>"`. Write down the mullions before and after.
- **JJ8 - Revit 2024, the batch.** Make JJ0's rig in Revit 2024 with the same name; then
  [`tools/jobs/add-curtain-grid-lines.yaml`](../../tools/jobs/add-curtain-grid-lines.yaml): `python tools/batch-prove.py tools/jobs/add-curtain-grid-lines.yaml --release 2024 --dry-run`
  and then with `--session <pid>`. Dry run 2026-12-09: *1 job(s): 1 WOULD RUN*. **Pass:** JJ1's and JJ2's answers,
  and the U-or-V set written down. Sign only with `accept add-curtain-grid-lines --release 2024`.
- **Where a by-hand `validate` above has no `--negative-set`**, it stops after its first leg and asks you to arrange
  a negative and press Enter. These rows read the first leg only: press **Ctrl+C** there. `--write` without
  `--apply` rolls every leg back.
