# Needs checking — Group AU

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-09-27 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group AU - `center-viewports-on-sheets`: each sheet's viewport moved to the centre of its title block (2026-09-27)

**Tracked as GitHub issue [#987](https://github.com/Ajmalpshaik/Heron-AI/issues/987) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**One fragment from one sitting on 2026-09-27, in Project1 on Revit 2024, and it is DRAFT.**
[`center-viewports-on-sheets`](../../brain/fragments/center-viewports-on-sheets/fragment.yaml) -
CENTER_VIEWPORTS_ON_SHEETS, FRG-SHT-020 - moves the one viewport on each sheet handed in so that its box's centre
sits on the centre of the sheet's title block, reporting where it was, where it went and the centre read back, in
millimetres on the paper. It compiles on every release from 2020 to 2027. It has run in a chat on the owner's
working model, and **a chat run is not a proof**: no fingerprint was taken and nothing was rolled back
([D-30](../DECISIONS.md)), so no row below is closed by it.

**Why it exists.** Four floor plans sat to one side of their A1 sheets, M-101 to M-104, after
`PLACE_VIEWS_ON_SHEET` placed them and their scale went from 1:50 to 1:75. Nothing in the library centred a
viewport: *"centre the view on the sheet"* resolved to `ALIGN_VIEWPORTS_ACROSS_SHEETS`, which copies a master
sheet's centre, and *"the plan is off to the side, centre it"* to `PLACE_HOSTED_FAMILY`, which places doors.

**The working runs, 2026-09-27 - chat runs, not a proof.** "heron ai bulding", Revit 2024, Heron session 46596,
Changes on. Each write was a `revit_read` FIND_SHEETS followed at once by `revit_change`
CENTER_VIEWPORTS_ON_SHEETS with `expect_from` naming that find. The title block centre is (422, 296) mm on every
sheet, and every viewport box is 531 x 443 mm in an 840 x 594 mm title block.

1. `numberOrNameContains=M-10`, four sheets - `centred` 4. M-101 (397, 299) to (422, 296); M-102 (397, 309);
   M-103 (395, 293); M-104 (387, 296); each read back at (422, 296). **Kept.**
2. The same again - M-101 to M-103 in `alreadyCentred`, nothing moved; **M-104 moved again**, from (392, 296).
3. The same again - `alreadyCentred` 4, `centred` 0.
4. After another chat added 90 air terminal tags to M-104's view: M-104 from (379, 296) to (422, 296), the other
   three already centred. Then once more - `alreadyCentred` 4, `centred` 0. **This is the read-back.**
5. FIND_VIEWS for the floor plan `Level 1 - Room Plan Layout`, handed in instead of a sheet - `refused` 1, named
   as not a sheet, `centred` 0.
6. `numberOrNameContains=Schedule -`, the three schedule sheets M-105 to M-107 - `noViewport` 3, `centred` 0.
7. **A measurement, with NOTHING kept.** Later that evening M-104 had been moved to (312, 303) mm - the owner's own
   placement, by the other chat's account - and `ALIGN_VIEWPORTS_ACROSS_SHEETS` run on the other three. To see where
   they stood, `heron_bridge_client.py validate` ran this fragment with no `--write`: no transaction was open, so Revit
   refused every move - *"Attempt to modify the model outside of transaction"* - and the refusal line reports where the
   viewport was. All four at (312, 303); boxes M-101 579 x 444, M-102 635 x 444, M-103 579 x 444, M-104 531 x 443 mm.
   The three that grew each have a colour fill legend inside the view. The refusal line gained those numbers for this
   run, **after runs 1 to 6** - a change to the report of a refusal only. What it found is
   [row 5b-237](../FRAGMENT-ISSUES.md). *Note 2026-10-17, [row 5b-350](../fragment-issues/section-5b-rows-326-350.md): this measurement leaned on Revit
   refusing every move with no transaction open, and that refusal is not the whole guarantee - a read run
   of another fragment reported it and still left an element in the model. The add-in now counts the model
   around every read, and the command line refuses this fragment, declared MODIFY, without `--write`. The
   numbers above stand as recorded; to measure again, see AU1.*

**WHY M-104 MOVED BETWEEN RUNS.** Another chat added 15 room tags to that view between runs 1 and 2, and 90 air
terminal tags between 3 and 4, and changed no crop, scale or placement. Each time the viewport's box centre on the
sheet had shifted left - 30 mm, then 43 mm - with the box still 531 x 443 mm. So annotating a placed view can move
it on its sheet; run this fragment last. Measured twice, on one view; why Revit does it was not looked into.

Every row runs on a TEST COPY of "heron ai bulding" - never the working model.

| # | Check | Expected |
|---|---|---|
| **AU1** | The proof ([D-30](../DECISIONS.md)). **Measure the test copy first**, because where its viewports sit depends on when it was saved - centred after the chat runs, at (312, 303) after the owner's placement that evening: `heron_bridge_client.py validate` with the job's setup, `--write` and no `--apply`, reports where each one was and is rolled back. (Run 7 above measured it with no `--write`; since 2026-10-17 the command line refuses that for a MODIFY fragment - [row 5b-350](../fragment-issues/section-5b-rows-326-350.md).) If all four are centred, on the test copy only: open M-101, select its viewport and drag it about 50 mm left. Then, with `HERON_CLIENT_ID=heron-pc` set and the test copy in front, `python tools/batch-prove.py tools/jobs/center-viewports-on-sheets-project1-2026-09-27.yaml --dry-run`, then the same without `--dry-run`. Then read the draft, sign it with `python brain/heron_validate.py accept center-viewports-on-sheets --by "Ajmal PS"`, and set `heron-status: PROVEN` | `PASS`. The positive - the four `Level 1 -` sheets: `centred` at least 1, and `findings` saying each moved sheet was where the measurement said and reads back at (422, 296). The negative - the three `Schedule -` sheets: `centred` 0 and `noViewport` 3. `POSITIVE EMPTY` with `alreadyCentred` 4 means the arrangement was skipped. Afterwards every viewport sits where it was before the run - both legs are rolled back, and the measurement repeated, `--write` and no `--apply`, confirms it **Proof read 2026-12-03 (D4, a cloud session, no Revit) - still owed.** Narrowed, not struck. The card is PROVEN at version 2, signed by Ajmal PS on 2026-11-02: Snowdon Towers Sample Architectural, Revit 2024, both legs rolled back - positive `centred 2` (A105 and SD105 read back at the title block centre, 533 and 381 mm), negative a sheet holding two viewports (`ambiguous 1`, AU3's case). So the proof and signature this item ends in exist. Not run: this item's own model (heron ai bulding), its negative - the three `Schedule -` sheets, `noViewport 3` - and the measure before and after. The issue lists AU1 as already settled; that is not matched here, so it is not struck. |
| **AU2** | The second route - the paper. On the WORKING model after the chat runs, open M-101 to M-104 and measure, or print them | The viewport's box sits with equal margins left and right, and top and bottom, inside the title block's outer edge - **measured on the sheet, not inferred from `centred`**. Read it against the box, not the drawing: a box taking in an elevation marker puts the plan off-centre by half the marker's distance, and the fragment reports that rather than hiding it **Proof read 2026-12-03 (D4, a cloud session, no Revit) - still owed.** The signed proof's `second_route` reads NOT ESTABLISHED: no sheet was measured on paper by anyone. |
| ~~**AU3**~~ | The ambiguous case - no sheet in this model has two viewports. On the test copy, drag a legend or a drafting view onto M-102 by hand, then in a chat: FIND_SHEETS `numberOrNameContains=M-102`, then CENTER_VIEWPORTS_ON_SHEETS with `expect_from` naming it | `ambiguous` 1 naming M-102, `centred` 0, and **neither viewport moved** - which one is the plan is not answerable, and moving the wrong one is worse than moving none **PASSED - matched 2026-12-03 (D4, a cloud session, no Revit) to the recorded proof; nothing was run again.** `center-viewports-on-sheets` is PROVEN at version 2 (signed 2026-11-02, Ajmal PS). Its negative leg ran on Snowdon Towers Sample Architectural, Revit 2024, rolled back, on sheet G000 Cover, which holds two viewports: `ambiguous 1`, `centred 0`, `aligned 0`, the finding *G000 Cover: 2 viewports - which one is the plan is not answerable, nothing moved*. That is this item's case on a sheet that already has two viewports, instead of a dragged legend. The run was rolled back, so *neither moved* rests on `centred 0` and the card's own finding, not on a measurement afterwards. |

**Deep reconciliation 2026-12-03 (D4, a cloud session, no Revit; issue #987; nothing was run and nothing signed).** Each owed item was read against the card's current version and the proof block on it as `main` holds it (model, release, positive and negative), and against DEPRECATED merges. An item is struck only where a recorded run on a named model covers its own case, negative included. Struck: AU3. Still owed: AU1 (narrowed - the issue lists it as already settled, but the signed proof ran another model and another negative) and AU2. Re-run on a new version: none.

**Written back 2026-11-12, read in a cloud container (no Revit) - nothing was run here.** Since this group was
written: `CENTER_VIEWPORTS_ON_SHEETS` reads PROVEN on its card, at version 2 - its `proof` block is signed by Ajmal
PS, 2026-11-02, on Snowdon Towers Sample Architectural (34,509 elements), Revit 2024, session 57392. So where this
page calls a card named here DRAFT, or says nothing has run in Revit, that was true when it was written and is out of
date as a statement about the card. Whether AU1 to AU3 were what that proof ran is NOT sorted here: for the owner.

### Ready to run (2026-12-09)

Written 2026-12-09 in a cloud session with no Revit - **NOT RUN, nothing passed.** `center-viewports-on-sheets`
is PROVEN at version 2 on Revit 2024 only (Snowdon Towers Sample Architectural), so `batch-prove` says ALREADY
on 2024. Every line on a **test copy** of "heron ai bulding", never the working model, with
`HERON_CLIENT_ID=heron-pc` and `--session <pid>`.

- **AU1 - a job, reused, on a new release (Revit 2027).** Only if Revit 2027 is on the PC - the draft-night-e
  header (2026-12-03) says the PC ran 2020 and 2024 only; DT1 says 2026 and 2027 are there too: look first.
  Open the test copy in Revit 2027 and Save As (it upgrades). Measure first:
  `python mcp/client/heron_bridge_client.py validate --session <pid> --write --setup find-sheets --keep-chain --setup-set "numberOrNameContains=Level 1 -" center-viewports-on-sheets < /dev/null`
  (rolled back; `findings` says where each viewport is). If all four are centred, drag M-101's viewport about
  50 mm left by hand and save. Then
  `python tools/batch-prove.py tools/jobs/center-viewports-on-sheets-project1-2026-09-27.yaml --release 2027 --session <pid>`
  ([the file](../../tools/jobs/center-viewports-on-sheets-project1-2026-09-27.yaml) - its header says 2024; the job is
  the same; dry run on 2026-12-09: `1 job(s): 1 WOULD RUN`). PASS: `PASS`; positive `centred` 1 or more, each
  moved sheet reading back at the title block centre; negative (the three `Schedule -` sheets) `centred` 0 and
  `noViewport` 3; the measure line again afterwards gives the same places as before. FAIL: `POSITIVE EMPTY`
  with `alreadyCentred` 4 (the drag was skipped), or `noViewport` not 3.
  **No Revit 2027:** the same measure line on Revit 2024 with `--negative-setup-set "numberOrNameContains=Schedule -"`
  and `--out %TEMP%\heron-work\au1-2024.json` added reads both legs on AU1's own model; write the numbers here.
  It is not a new proof (2024 is recorded) - only AU1's model and negative, seen.
- **AU2 - the paper, by eye (Revit 2024, the WORKING model, read only).** Open M-101 to M-104, or print them to
  PDF. Measure from the viewport's box to the title block's outer edge on all four sides. PASS: left equals
  right and top equals bottom, within about 1 mm, on all four sheets. FAIL: a margin that differs - write the
  four numbers down; if the box takes in an elevation marker, say so (the box, not the drawing, is centred).
