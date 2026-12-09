# Needs checking — Group FC

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-10-17 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads it, so a row here is seen
> exactly as it was seen there.

## Group FC - put one view where another is, on every sheet it is on: `PLACE_VIEW_ON_SHEET` version 2 (2026-10-17)

**Tracked as GitHub issue [#987](https://github.com/Ajmalpshaik/Heron-AI/issues/987) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

Found on a real project in Revit 2020: a shop-drawing legend NOTES sits on four sheets, and at the as-built
issue its copy AS-BUILT NOTES has to go exactly where NOTES is, on every one. Heron had no tool for it.
[FRAGMENT-ISSUES row 5b-540](../fragment-issues/section-5b-rows-526-550.md).

**What was built - version 2 of the same capability, not a new one.** `PLACE_VIEW_ON_SHEET` takes a new
optional `oldViewId`: the one view in `views` goes where the old view sits - on every sheet the old view
is on, or only on `sheetId` when one is named - and the old view comes off those sheets. The old view
stays in the project. For a viewport: a new viewport at the old box centre, the old viewport type, its
rotation and, from Revit 2022, its title position; then the old one is deleted. For a schedule: the new
schedule at the old one's top-left corner. `at` is an offset in mm from where the old view sat - `0,0,0`
is the job. Each sheet is all or nothing, and the whole run is one undo. `sheetId` may now be left out.

**What is compiled and what is not run.** Fragment compiled on all eight releases 2020 to 2027
(`tools/check-fragments-compile.py`, 2026-10-17); the add-in, which now resolves `oldViewId` by view name,
built on all eight (`tools/check-compile.py`). **None of it has run in Revit.** Version 1's proof is kept
on the card as a record and is stale, so the card is DRAFT. The binding of `oldViewId` and `sheetId` when
left out is the add-in's `absent:` rule, which needs the add-in from this change deployed.

**A SCRATCH PROJECT, IN A LOCAL SESSION ON THE OWNER'S PC - NEVER THE REAL 4355 MODEL.** Make *Heron Swap
Scratch* from any template, Revit 2020 first:

1. Sheets **HSW-01**, **HSW-02**, **HSW-03**, **HSW-04**, any title block.
2. A legend **NOTES** with a text note in it. Place it on HSW-01 and on HSW-02. Give the two viewports
   **different viewport types** - one with a title, one *No Title* - and on HSW-01 drag the title away
   from its default place and **pin** the viewport.
3. Duplicate NOTES (Duplicate with Detailing), rename it **AS-BUILT NOTES**, change its text, place it on
   **no** sheet.
4. A schedule **HSW SCHEDULE A** placed on HSW-03; a second schedule **HSW SCHEDULE B** on no sheet.
5. A drafting view **HSW DRAFT A** placed on HSW-04 with its **detail number set to 7**, **HSW DRAFT B**
   placed on HSW-01, and **HSW DRAFT C** on no sheet.
6. A floor plan **Level 1** on no sheet, for FC9 - the template's own is enough. Save.
7. Before each run, note where each old viewport sits (a detail line snapped to its centre, or its
   position read off the sheet).

| # | Run | Look for |
|---|---|---|
| **FC1** | **The D-30 positive - the legend.** `oldViewId` NOTES, `views` AS-BUILT NOTES, `at` 0,0,0, `sheetId` left out: the second job of `tools/jobs/place-view-on-sheet-swap-2026-10-17.yaml` | the binding note *sheetId not given - "none"*; two lines in `swapped`, HSW-01 and HSW-02, each *'NOTES' gone, 'AS-BUILT NOTES' in its place - centre 0.0 mm from the old one*, each with **its own sheet's** viewport type, HSW-01's *pinned as before*; on 2022 and later *title position copied*, on 2020 and 2021 *title where Revit draws a new one*; `placed` two ids; `notDone` and `refused` empty **Proof read 2026-12-03 (D4, a cloud session, no Revit) - RE-RUN ON VERSION 5.** This item names version 2. `place-view-on-sheet` is now version 5 and PROVEN (2026-11-02, Ajmal PS, Snowdon Towers Sample Architectural, Revit 2024, rolled back), but that proof placed one view with no `oldViewId` (`replacing false`, `swapped 0`): no swap case has ever run. The legend swap on two sheets is unproved. Run on version 5. |
| **FC2** | **The schedule.** `oldViewId` HSW SCHEDULE A, `views` HSW SCHEDULE B, `at` 0,0,0: the first job | one line, HSW-03, *corner 0.0 mm from the old one* and *a schedule has no viewport type* **Proof read 2026-12-03 (D4, a cloud session, no Revit) - RE-RUN ON VERSION 5.** This item names version 2. `place-view-on-sheet` is now version 5 and PROVEN (2026-11-02, Ajmal PS, Snowdon Towers Sample Architectural, Revit 2024, rolled back), but that proof placed one view with no `oldViewId` (`replacing false`, `swapped 0`): no swap case has ever run. The schedule swap is unproved. Run on version 5. |
| **FC3** | **The D-30 negative - the new view already on a sheet.** `oldViewId` HSW DRAFT A, `views` HSW DRAFT B: both jobs' `negative-set` | `swapped` and `placed` empty; `notDone` names HSW-04 - *Revit will not put 'HSW DRAFT B' here - it is on sheet HSW-01* - and *Nothing on this sheet was changed*; `refused` holds HSW-04's id. After the run DRAFT A is still on HSW-04 and DRAFT B still on HSW-01 **Proof read 2026-12-03 (D4, a cloud session, no Revit) - RE-RUN ON VERSION 5.** This item names version 2. `place-view-on-sheet` is now version 5 and PROVEN (2026-11-02, Ajmal PS, Snowdon Towers Sample Architectural, Revit 2024, rolled back), but that proof placed one view with no `oldViewId` (`replacing false`, `swapped 0`): no swap case has ever run. The proof's negative was a plan already on a sheet (`refused 1`, `placed 0`), not this item's swap onto a sheet that already holds the new view. Run on version 5. |
| **FC4** | **The refusals.** `views` NOTES with `oldViewId` NOTES; then `views` HSW SCHEDULE B with `oldViewId` NOTES; then `oldViewId` AS-BUILT NOTES (on no sheet); then FC1 with `sheetId` HSW-03; then version 1 with `sheetId` left out and no `oldViewId` | each says why in `notDone` and changes nothing: *both 'NOTES'*; *not the same kind*; *not on any sheet*; *not on sheet HSW-03*; *No sheet was named* with the views in `refused` **Proof read 2026-12-03 (D4, a cloud session, no Revit) - RE-RUN ON VERSION 5.** This item names version 2. `place-view-on-sheet` is now version 5 and PROVEN (2026-11-02, Ajmal PS, Snowdon Towers Sample Architectural, Revit 2024, rolled back), but that proof placed one view with no `oldViewId` (`replacing false`, `swapped 0`): no swap case has ever run. None of the five refusals ran. Run on version 5. |
| **FC5** | **Kept, and looked at - the second route.** FC1 once with the change KEPT (`try-once`, or `revit_change` after it is PROVEN), then open HSW-01 and HSW-02 | AS-BUILT NOTES exactly where NOTES was - on the detail line noted in step 7; the title shown on one and hidden on the other, as before; the title on HSW-01 where it was dragged (2022 and later); NOTES still in the Project Browser under Legends; **one Ctrl+Z** puts NOTES back on both sheets **Proof read 2026-12-03 (D4, a cloud session, no Revit) - RE-RUN ON VERSION 5.** This item names version 2. `place-view-on-sheet` is now version 5 and PROVEN (2026-11-02, Ajmal PS, Snowdon Towers Sample Architectural, Revit 2024, rolled back), but that proof placed one view with no `oldViewId` (`replacing false`, `swapped 0`): no swap case has ever run. No run was kept and looked at. Run on version 5. |
| **FC6** | **The new view already on one of the sheets.** Place AS-BUILT NOTES on HSW-02 by hand, then run FC1 | HSW-01 swapped; HSW-02 in `notDone` - *already on this sheet ... would show it twice* - and left exactly as it was **Proof read 2026-12-03 (D4, a cloud session, no Revit) - RE-RUN ON VERSION 5.** This item names version 2. `place-view-on-sheet` is now version 5 and PROVEN (2026-11-02, Ajmal PS, Snowdon Towers Sample Architectural, Revit 2024, rolled back), but that proof placed one view with no `oldViewId` (`replacing false`, `swapped 0`): no swap case has ever run. Run on version 5. |
| **FC7** | **A split schedule (2022 and later).** Split HSW SCHEDULE A on HSW-03 into two pieces, then run FC2 | *split into 2 pieces ... Merge it back into one*; nothing changed **Proof read 2026-12-03 (D4, a cloud session, no Revit) - RE-RUN ON VERSION 5.** This item names version 2. `place-view-on-sheet` is now version 5 and PROVEN (2026-11-02, Ajmal PS, Snowdon Towers Sample Architectural, Revit 2024, rolled back), but that proof placed one view with no `oldViewId` (`replacing false`, `swapped 0`): no swap case has ever run. Run on version 5, Revit 2022 or later. |
| **FC8** | FC1 to FC3 once on **Revit 2020** and once on **2027** | the same answers, except the title line. The members were read off the reference assemblies for every release and compiled, not run **Proof read 2026-12-03 (D4, a cloud session, no Revit) - RE-RUN ON VERSION 5.** This item names version 2. `place-view-on-sheet` is now version 5 and PROVEN (2026-11-02, Ajmal PS, Snowdon Towers Sample Architectural, Revit 2024, rolled back), but that proof placed one view with no `oldViewId` (`replacing false`, `swapped 0`): no swap case has ever run. Revit 2020 and 2027: no run of either. Run on version 5. |
| ~~**FC9**~~ | **Version 1 still works.** The placing job as version 1 was proved: one free view, a sheet, a point | `placed` one viewport id, `swapped` and `notDone` empty - version 1's proof, re-run so the card can be signed again **PASSED - matched 2026-12-03 (D4, a cloud session, no Revit) to the recorded proof; nothing was run again.** `place-view-on-sheet` is PROVEN at version 5 (signed 2026-11-02, Ajmal PS). Its positive leg ran on Snowdon Towers Sample Architectural, Revit 2024, rolled back, with no `oldViewId`: one free view (L2 Wall Top) onto one sheet at a point, `placed 1` (viewport 2492864), `swapped 0`, `notDone 0`, `refused 0`. That is version 1's case this item names. The negative leg, a plan already on a sheet, was refused, `placed 0`. |
| **FC10** | **A drafting view keeps its detail number.** `oldViewId` HSW DRAFT A, `views` HSW DRAFT C, `at` 0,0,0 | one line, HSW-04, *detail number 7 kept*; DRAFT C's viewport reads 7 in Properties **Proof read 2026-12-03 (D4, a cloud session, no Revit) - RE-RUN ON VERSION 5.** This item names version 2. `place-view-on-sheet` is now version 5 and PROVEN (2026-11-02, Ajmal PS, Snowdon Towers Sample Architectural, Revit 2024, rolled back), but that proof placed one view with no `oldViewId` (`replacing false`, `swapped 0`): no swap case has ever run. The detail number carried over is unproved. Run on version 5. |

**Deep reconciliation 2026-12-03 (D4, a cloud session, no Revit; issue #987; nothing was run and nothing signed).** Each owed item was read against the card's current version and the proof block on it as `main` holds it (model, release, positive and negative), and against DEPRECATED merges. An item is struck only where a recorded run on a named model covers its own case, negative included. Struck: FC9. Re-run on version 5: FC1 to FC8 and FC10 - the card moved from version 2 to version 5 and its proof placed a view with no `oldViewId`, so no swap case has ever run. Still owed: none besides those.

**Written back 2026-11-12, read in a cloud container (no Revit) - nothing was run here.** Since this group was
written: `PLACE_VIEW_ON_SHEET` reads PROVEN on its card, at version 5 - its `proof` block is signed by Ajmal PS,
2026-11-02, on Snowdon Towers Sample Architectural (34,509 elements), Revit 2024, session 57392. So where this page
calls a card named here DRAFT, or says nothing has run in Revit, that was true when it was written and is out of date
as a statement about the card. Whether FC1 to FC10 were what that proof ran is NOT sorted here: for the owner.

### Ready to run (2026-12-09)

Written 2026-12-09 in a cloud session with no Revit - **NOT RUN, nothing passed.** `place-view-on-sheet` is
PROVEN at version 5 on Revit 2024 only, and that proof swapped nothing, so `batch-prove` says ALREADY on 2024 and
every swap is new. The model: **"Heron Swap Scratch"**, made by hand in **Revit 2020** as steps 1 to 7 above say,
saved, never the 4355 model. `HERON_CLIENT_ID=heron-pc` and `--session <pid>` on every command line. Chat lines
with **Ask to Keep ON**.

- **FC1 and FC3 - one job (Revit 2020).**
  `python tools/batch-prove.py tools/jobs/j9-fc-swap-legend-new-releases-2026-12-09.yaml --release 2020 --session <pid>`
  ([the file](../../tools/jobs/j9-fc-swap-legend-new-releases-2026-12-09.yaml); dry run on 2026-12-09: `1 job(s):
  1 WOULD RUN`). PASS: `PASS`; positive two lines in `swapped`, HSW-01 and HSW-02, each *centre 0.0 mm from the
  old one* with its own sheet's viewport type, HSW-01 *pinned as before*, *title where Revit draws a new one*;
  negative `swapped` and `placed` empty, HSW-04 in `notDone`. FAIL: any other verdict, or a centre not 0.0 mm.
- **FC8 - the same job on Revit 2027.** Only if Revit 2027 is on the PC (draft-night-e's header of 2026-12-03 says
  2020 and 2024 only) - look first. Open Heron Swap Scratch in Revit 2027, Save As under the same title, then
  `python tools/batch-prove.py tools/jobs/j9-fc-swap-legend-new-releases-2026-12-09.yaml --release 2027 --session <pid>`
  (`1 job(s): 1 WOULD RUN`). PASS: as FC1, but *title position copied*. FAIL: as FC1. FC2 on each release is the
  chat line below, run once on each.
- **FC2 - the chat (Revit 2020).** Type: *"put HSW SCHEDULE B where HSW SCHEDULE A is"*. PASS: one line, HSW-03,
  *corner 0.0 mm from the old one* and *a schedule has no viewport type*. FAIL: another sheet, or a corner off.
  Press **Discard**.
- **FC4 - the chat, five refusals.** Type each, one at a time: *"put NOTES where NOTES is"*; *"put HSW SCHEDULE B
  where NOTES is"*; *"put NOTES where AS-BUILT NOTES is"*; *"put AS-BUILT NOTES where NOTES is, on sheet HSW-03
  only"*; *"place AS-BUILT NOTES on a sheet"* (no sheet named). PASS: each changes nothing and says, in turn,
  *both 'NOTES'*; *not the same kind*; *not on any sheet*; *not on sheet HSW-03*; *No sheet was named*. FAIL: any
  one places or moves a view.
- **FC5 - the chat, KEPT, then a look.** Type: *"put AS-BUILT NOTES where NOTES is, on every sheet NOTES is on"*.
  Press **Keep**. Open HSW-01 and HSW-02. PASS: AS-BUILT NOTES on the detail lines of step 7; the title shown on
  one and hidden on the other, as before; NOTES still in the Project Browser under Legends; **one Ctrl+Z** puts
  NOTES back on both sheets. FAIL: off the detail line, a title changed, or Undo needs more than one press. (The
  title dragged on HSW-01 staying put is 2022 and later - not judged on 2020.)
- **FC6 - by hand, then the chat.** Place AS-BUILT NOTES on HSW-02 by hand. Type the FC5 sentence. PASS: HSW-01
  swapped; HSW-02 in `notDone` - *already on this sheet ... would show it twice* - and left as it was. FAIL:
  HSW-02 changed. **Discard**, then take AS-BUILT NOTES off HSW-02 by hand.
- **FC7 - Revit 2022 or later (a 2024 Save As of the scratch).** Split HSW SCHEDULE A on HSW-03 into two pieces
  (Split Schedule Table). Type the FC2 sentence. PASS: *split into 2 pieces ... Merge it back into one*, nothing
  changed. FAIL: one piece swapped.
- **FC10 - the chat (Revit 2020).** Type: *"put HSW DRAFT C where HSW DRAFT A is"*. Press **Keep**. Select DRAFT C's
  viewport on HSW-04. PASS: one line, HSW-04, *detail number 7 kept*, and Properties reads Detail Number 7. FAIL:
  another number. **Ctrl+Z**.
