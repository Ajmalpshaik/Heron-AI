# Needs checking — Group FG

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-10-17 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group FG - which sheets a view is on, each box on the paper, and boxes off the title block or over each other: `LIST_VIEWS_ON_SHEET` version 2 (2026-10-17)

**Tracked as GitHub issue [#987](https://github.com/Ajmalpshaik/Heron-AI/issues/987) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

[FRAGMENT-ISSUES row 5b-560](../fragment-issues/section-5b-rows-551-575.md). `LIST_VIEWS_ON_SHEET` (FRG-SHT-027)
was widened, not replaced: every sheet (`sheetNumber` left out or `all`), one view by name across sheets
(`viewName`), each viewport's and schedule's box corner to corner in millimetres with its viewport type, and two
checks - a box past its sheet's title block and two boxes overlapping, each with how many millimetres.

**What is compiled and what is not run.** It builds on all eight releases 2020 to 2027
(`tools/check-fragments-compile.py`, 2026-10-17), every Revit member it calls exists with the same signature on
all eight (`tools/api-surface --members`), and `tests/test_list_views_on_sheet.py` holds its rules as text.
**None of it has run in Revit.** It is DRAFT.

**A NEW SCRATCH PROJECT, in a local session on your own PC - never the 4355 model and never any job model.**
The arrangement is in
[`tools/jobs/list-views-on-sheet-v2-scratch-2026-10-17.yaml`](../../tools/jobs/list-views-on-sheet-v2-scratch-2026-10-17.yaml):
a legend `HERON TEST LEGEND` on S-01 (its box dragged past the title block's right edge by about 50 mm) and on
S-02 (its box over a corner of the Level 2 plan), S-03 a clean sheet with the Site plan alone, S-04 nothing.
Revit 2020 first. The tool is a read, so nothing it does needs Keep or Discard.

| # | Run | Look for |
|---|---|---|
| **FG1** | `python tools/batch-prove.py tools/jobs/list-views-on-sheet-v2-scratch-2026-10-17.yaml` with the scratch project in front | Job 3 PASS - the legend on S-01 and S-02 and nowhere else, the empty S-04 giving nothing. **The D-30 pair.** Read the job's own notes for jobs 1 and 2: job 1 is expected to read NEG NOT EMPTY, and what decides it is `offTitleBlockCount` 0 and `overlapCount` 0 on the clean sheet S-03 **Proof read 2026-12-03 (D4, a cloud session, no Revit) - still owed.** Narrowed. `list-views-on-sheet` v2 is PROVEN (2026-10-18, Ajmal PS, Project2, Revit 2020, rolled back): sheet A101 with one view, box (158, 31) to (687, 561) mm, centre (422, 296), `offTitleBlockCount 0`, `overlapCount 0`; negative the empty sheet A102, *Nothing is placed on it*. So the signed pair and the empty-sheet negative exist. Not run: this item's arrangement - the legend on S-01 and S-02, a box past the title block, a box over another, S-03 clean. `offTitleBlock` and `overlaps` have never held a row in a recorded run. |
| **FG2** | On S-01, select the legend's viewport and measure its box's right edge against the title block's with the Measure tool | Within a millimetre or two of the "mm on the right" `offTitleBlock` gives. A box said off on the LEFT, or an amount near 0.05 or 15000, means a side or a unit is wrong **Proof read 2026-12-03 (D4, a cloud session, no Revit) - still owed.** No box off its title block in any recorded run; the Measure tool was not used. |
| **FG3** | On S-02, compare the overlap's "W x H mm" with the two boxes in the same answer | W and H are where the two boxes share width and height. Then move the legend clear by hand and ask again: `overlapCount` 0 **Proof read 2026-12-03 (D4, a cloud session, no Revit) - still owed.** No overlap in any recorded run; the proof's one sheet had one view. |
| **FG4** | Give the legend's viewport a title (viewport type with title) and drag the title out past the title block, the box itself inside | `offTitleBlock` stays EMPTY - `GetBoxOutline` is the view without its title, which is RevitAPI.xml's word on 2024 and has not been seen on a sheet. If the title counts, write down the release **Proof read 2026-12-03 (D4, a cloud session, no Revit) - still owed.** No viewport title was dragged out in any recorded run. |
| **FG5** | A viewport whose view has a visible crop region and an elevation marker off to one side | The box takes in the marker - write down whether Revit's own selection box on the sheet agrees with the box given **Proof read 2026-12-03 (D4, a cloud session, no Revit) - still owed.** No view with an elevation marker or crop region was read in any recorded run. |
| **FG6** | Ask with `viewName` set to part of the legend's name only, e.g. `HERON TEST` | No row; `viewProblem` says no view by that name, and lists `HERON TEST LEGEND` among the names that hold it - never the legend's rows from a part of its name **Proof read 2026-12-03 (D4, a cloud session, no Revit) - still owed.** The proof read one sheet by number and `viewName` was empty. A part of a name was never asked. |
| **FG7** | Delete S-03's title block, keep its Site plan, and ask for every sheet | S-03 named in `notChecked`, never counted clean. Put the title block back **Proof read 2026-12-03 (D4, a cloud session, no Revit) - still owed.** No sheet without a title block (`notChecked`) in any recorded run. |
| **FG8** | A schedule on S-03, split into two pieces (Revit 2022 or later) and one piece dragged over the Site plan | One schedule row with two boxes, and one overlap naming the schedule and the plan **Proof read 2026-12-03 (D4, a cloud session, no Revit) - still owed.** No split schedule in any recorded run. |
| **FG9** | FG1 once on Revit 2024 and once on 2027 | The same answers - one implementation for every release **Proof read 2026-12-03 (D4, a cloud session, no Revit) - still owed.** The only recorded run is Revit 2020. None on 2024 or 2027. |
| **FG10** | In the chat, *"which sheets is this legend on"*, *"does any view run off the sheet"*, *"check the sheets for overlapping viewports"* | Each reaches `LIST_VIEWS_ON_SHEET` through `revit_read`, and the answer says the boxes and amounts in millimetres **Proof read 2026-12-03 (D4, a cloud session, no Revit) - still owed.** Half is read here, not run: `heron_lookup` returned LIST_VIEWS_ON_SHEET (FRG-SHT-027, PROVEN, `revit_read`) for each of the three sentences, on the identity route and with no Revit to run the version filter. That is a library reading, not a chat. The answer saying the boxes and amounts in millimetres has no recorded run. |

**Deep reconciliation 2026-12-03 (D4, a cloud session, no Revit; issue #987; nothing was run and nothing signed).** Each owed item was read against the card's current version and the proof block on it as `main` holds it (model, release, positive and negative), and against DEPRECATED merges. An item is struck only where a recorded run on a named model covers its own case, negative included. Struck: none. Still owed: FG1 to FG10. The signed proof (`list-views-on-sheet` v2, Revit 2020) read one sheet with one view and one empty sheet; no box off a title block and no overlap has ever been read in a recorded run.

**Written back 2026-11-12, read in a cloud container (no Revit) - nothing was run here.** Since this group was
written: `LIST_VIEWS_ON_SHEET` reads PROVEN on its card, at version 2 - its `proof` block is signed by Ajmal PS,
2026-10-18, on Project2 (3,027 elements), Revit 2020, session 13520. So where this page calls a card named here DRAFT,
or says nothing has run in Revit, that was true when it was written and is out of date as a statement about the card.
Whether FG1 to FG10 were what that proof ran is NOT sorted here: for the owner.

### Ready to run (2026-12-09)

Written in a cloud session with **no Revit - NOT RUN, nothing signed.** `list-views-on-sheet` is PROVEN at version 2
on **Revit 2020** only (Project2), so the job file [`list-views-on-sheet-v2-scratch-2026-10-17.yaml`](../../tools/jobs/list-views-on-sheet-v2-scratch-2026-10-17.yaml)
reads `3 ALREADY` as it stands and `3 WOULD RUN` with `--release 2024` or `--release 2027` (dry run, 2026-12-09). It
names the card three times, so a real run stops until `--replace` is added; the draft left is job 3's, the proof.
The model is the file's own scratch, `heron-sheets-scratch.rvt`, arranged by hand as its header says (S-01 to S-04,
`HERON TEST LEGEND`), and for 2024 or 2027 a copy of it opened in that Revit and saved. The file has no `in:`: keep
the scratch in front. **Order:** the job runs first; FG7 and FG8 change S-03 by hand afterwards. For the chat checks,
*Ask to Keep* does not matter - every one is a read.

- **FG1 - the arrangement and the pair (J on 2024; C on 2020).** Revit 2024, the copy in front:
  `python tools/batch-prove.py tools/jobs/list-views-on-sheet-v2-scratch-2026-10-17.yaml --release 2024 --replace
  --session <2024 pid>`. **PASS:** job 3 `PASS` - the legend on S-01 and S-02 and nowhere else, S-04 giving nothing;
  job 1 `NEG NOT EMPTY` is expected, and on S-03 `offTitleBlockCount` 0 and `overlapCount` 0. **FAIL:** job 3 any other
  verdict, or either count above 0 on S-03. On Revit 2020 the job says ALREADY, so in the chat: *"list the views on
  every sheet with their boxes"* - **PASS:** the same answers as the 2024 run.
- **FG2 - off the title block, by eye (C).** On S-01 select the legend's viewport; with Measure, measure from the
  title block's right edge to the box's right edge. In the chat: *"list the views on sheet S-01"*. **PASS:**
  `offTitleBlock` names the legend, the RIGHT side, within 1-2 mm of what you measured. **FAIL:** the LEFT side, or an
  amount near 0.05 or 15000.
- **FG3 - the overlap (C).** In the chat: *"check sheet S-02 for overlapping viewports"*. **PASS:** the overlap's
  "W x H mm" is where the legend's and Level 2's boxes in the same answer share width and height. Then drag the legend
  clear and ask again - `overlapCount` 0. **FAIL:** W or H not matching the two boxes, or not 0 after the move.
- **FG4 - the viewport title (C).** Give the legend's viewport a type with a title, drag the title past the title
  block, the box still inside. *"list the views on sheet S-01"*. **PASS:** `offTitleBlock` EMPTY. **FAIL:** it names
  the legend - write down the release. Put the viewport back.
- **FG5 - crop region and elevation marker (C).** Place a plan whose crop region is visible and whose elevation
  marker sits off to one side. *"list the views on that sheet"*. **PASS:** the box takes in the marker AND agrees with
  Revit's own selection box round the viewport. **FAIL:** they disagree - write down by how much.
- **FG6 - part of a name (C).** *"which sheets is the view HERON TEST on"*. **PASS:** no row; `viewProblem` says no
  view by that name and lists `HERON TEST LEGEND` among names that hold it. **FAIL:** the legend's rows come back.
- **FG7 - no title block (C), after the job.** Delete S-03's title block, keep the Site plan. *"does any view run off
  the sheet"*. **PASS:** S-03 named in `notChecked`, not counted clean. **FAIL:** S-03 counted clean. Undo the delete.
- **FG8 - a split schedule (C), Revit 2024 copy only, after the job.** Place a schedule on S-03, split it in two, drag
  one piece over the Site plan. *"check the sheets for overlapping viewports"*. **PASS:** one schedule row with two
  boxes, one overlap naming the schedule and the plan. **FAIL:** one box, or no overlap. Undo afterwards.
- **FG9 - the same on 2024 and 2027 (J).** 2024 is FG1's command. 2027:
  `python tools/batch-prove.py tools/jobs/list-views-on-sheet-v2-scratch-2026-10-17.yaml --release 2027 --replace
  --session <2027 pid>`. **PASS:** the same verdicts and answers as 2024. Then `python brain/heron_validate.py review
  list-views-on-sheet@2024` (and `@2027`); `accept ... --release` only on your word. **X if Revit 2027 is not on the PC**
  (on 2026-12-03 it ran 2020 and 2024 only, per [`draft-night-e-revit2025plus-2026-12-03.yaml`](../../tools/jobs/draft-night-e-revit2025plus-2026-12-03.yaml)).
- **FG10 - the chat route (C).** Type each: *"which sheets is this legend on"* (the legend selected in the Project
  Browser), *"does any view run off the sheet"*, *"check the sheets for overlapping viewports"*. **PASS:** each answer
  comes from `LIST_VIEWS_ON_SHEET` through `revit_read` and gives boxes and amounts in millimetres. **FAIL:** another
  tool answers, or no millimetres.
