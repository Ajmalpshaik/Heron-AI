# Needs checking — Group DL

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-10-12 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group DL - text note wording, spot and keynote reads, datum elbows, line and fill patterns, line styles, dimensions by value (2026-10-12)

**Tracked as GitHub issue [#984](https://github.com/Ajmalpshaik/Heron-AI/issues/984) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Reconciled 2026-12-03 (D2, a cloud session, no Revit; issue [#984](https://github.com/Ajmalpshaik/Heron-AI/issues/984)).** Each owed item was read against the proof block on its card as `main` holds it, and against every other recorded run of that card in the register. Nothing was run again and nothing was signed. An item is struck only where a recorded run on a named model ran its own case, positive and negative, on the release it asks. Every card here is PROVEN and none is stale (`tools/check-signatures.py`): `report-spot-dimensions` is version 2 (the version DL10 names), `create-line-style` is version 4, `edit-text-values` is version 10, the rest are version 1. Their proofs ran on other models than this group's arrangement (*Project2* on Revit 2020, 2026-10-18; Snowdon Towers Sample Architectural on Revit 2024 for the keynotes), so only DL9, a signing step, is struck. **Struck: DL9. Still owed: DL1 to DL8, DL10, DL11, DL12, DL14. Re-run on a new version: none.** DL13 was struck already.

The third batch of the gap fill (`work-notes/plans/gap-fill-2026-10-12.md` *(retired 2026-12-04, row 5b-2146 - its rules in the `heron-fragment-author` agent, its limits in [52](../52-revit-ribbon-coverage.md#the-api-cannot-do-it-or-needs-another-api))*),
the annotation jobs no fragment did.

**What was built.** One widening and seven new capabilities:

- `EDIT_TEXT_VALUES` **version 3** (FRG-PAR-009, DRAFT before and after): a text note's own wording is one
  more field, `Text`, read and written through the note, and mode `set` writes a note's whole wording. It
  already did prefix, suffix and replace on any parameter or name, so a second text fragment was not added.
- `REPORT_SPOT_DIMENSIONS` (FRG-VIEW-122): every spot elevation, coordinate and slope, its text and what it
  measures, and spots measuring nothing. `ADD_SPOT_ELEVATIONS` places them and reads none.
- `REPORT_KEYNOTES` (FRG-VIEW-123): keynote tags and every keynote value on types and materials, against the
  loaded keynote table.
- `ADD_DATUM_LEADERS` (FRG-VIEW-124): the elbow on grid and level heads in a view. `SET_DATUM_BUBBLES` shows
  and hides the bubble and adds no elbow.
- `CREATE_LINE_PATTERN`, `CREATE_LINE_STYLE`, `CREATE_FILL_PATTERN` (FRG-VIEW-125 to 127): made, or replaced
  in place on the caller's word. `REMAP_LINE_STYLES` and the transfer fragments move or copy styles; none
  made one.
- `SELECT_DIMENSIONS_BY_VALUE` (FRG-SEL-035): linear dimensions by measured value, handed on to
  `OVERRIDE_GRAPHICS_IN_VIEW` - the colour-by-value job as two fragments that each do one thing.

**A binding rule found while building, applied to every card in the gap fill.** The add-in refuses an absent
`source: request` need unless it is a `bool` marked `optional: true` (`HeronBindingNote.AbsentValue`). So a
view, link, phase or point list that may be left out is a **string** read inside the fragment, empty meaning
"every view" or "the only link", and the job files pass every value - `""` or `0` where the default is meant.

**Measured without Revit, 2026-10-12.** Every Revit API member was read off `RevitAPI.xml` for all eight
releases; all eight compile on 2020, 2024 and 2027 and pass the author gate; the job file reads `8 WOULD RUN`
under `batch-prove --dry-run`. **Nothing below has run in Revit.**

Never on a working project. With `HERON_CLIENT_ID=heron-pc`, `--session <process id>` when two Revits are
connected, and `< /dev/null` on every line.

| # | Run | Look for |
|---|---|---|
| **DL1** | Arrange on **Revit 2024**: the scratch project the header of [`gap-fill-annotation-2026-10-12.yaml`](../../tools/jobs/gap-fill-annotation-2026-10-12.yaml) describes, saved as **Heron Gap Fill Annotation Test** | the text notes, spots, keynotes, grids, dimensions and the empty section all there **Proof read 2026-12-03 (D2, a cloud session, no Revit; issue [#984](https://github.com/Ajmalpshaik/Heron-AI/issues/984)) - STILL OWED.** Arrangement step (Revit 2024, the scratch project the job file describes). Nothing records it. |
| **DL2** | `python tools/batch-prove.py tools/jobs/gap-fill-annotation-2026-10-12.yaml`, PROJECT-TITLE filled | edit-text-values `changed` 2 then 0; spots 4 then 0; keynotes `tagCount` 2 then 0 and `missingFromTable` naming 99 99 99; elbows 4 then 0; line pattern made then refused; line style made then refused; fill pattern made then refused; dimensions 3 then 0. Look at the plan afterwards - nothing left: rollback has failed on this PC before (BD1) **Proof read 2026-12-03 (D2, a cloud session, no Revit; issue [#984](https://github.com/Ajmalpshaik/Heron-AI/issues/984)) - STILL OWED.** **Part answered, on other models.** Each card has its own signed proof, all rolled back: `create-line-pattern` made *Heron Centre* (dash 12, space 3, dot, space 3) and refused a pattern that starts with a space; `create-fill-pattern` made *Heron Tile 600* and refused spacing 0 (both Revit 2020, *Project2*, 2026-10-18); `report-spot-dimensions` read 1 dimension then 0 in another view; `select-dimensions-by-value` matched 1 then 0; `add-datum-leaders` added 3 on grids then refused a text note as *not a grid or level*; `report-keynotes` read 3 tags then 0 (Revit 2024, Snowdon Towers Sample Architectural, 2026-11-02); `edit-text-values` changed 2 levels then 0 (Revit 2024, 2026-11-24). Not run as written: this item's own arrangement and counts (2 notes, 4 spots, 4 elbows, 3 dimensions, keynotes 99 99 99 missing from the table), a line style made then refused in a project, and the look at the plan afterwards. |
| **DL3** | edit-text-values by hand, field Text, mode set, on one note | the note reads exactly the text given, with no stray line break at its end **Proof read 2026-12-03 (D2, a cloud session, no Revit; issue [#984](https://github.com/Ajmalpshaik/Heron-AI/issues/984)) - STILL OWED.** The version 4 run of 2026-10-17 (Revit 2020, rolled back) did `set` on a note, 8 paragraphs to 3, and read an edit back through the read tool, but its record does not say that no break was left at the end of the text, which is this item's look-for. The card is now version 10. |
| **DL4** | report-spot-dimensions after deleting the floor under one spot | that spot in `onNothing` **Proof read 2026-12-03 (D2, a cloud session, no Revit; issue [#984](https://github.com/Ajmalpshaik/Heron-AI/issues/984)) - STILL OWED.** No recorded run: the proof's models had no spot dimensions (0 spots), so `onNothing` never had a spot to name. |
| **DL5** | add-datum-leaders by hand, kept, then the same again | `added` 4, then `alreadyHad` 4 - and each elbow draggable in the plan **Proof read 2026-12-03 (D2, a cloud session, no Revit; issue [#984](https://github.com/Ajmalpshaik/Heron-AI/issues/984)) - STILL OWED.** The kept run: nothing recorded. The proof (Revit 2020, rolled back) added 3 elbows on 3 grids and read them back; the second call reading `alreadyHad` and the elbow being draggable were not run. |
| **DL6** | create-line-style updateExisting on Heron Setout with colour 255,0,0 | readBack shows red; a line already drawn in it turns red **Proof read 2026-12-03 (D2, a cloud session, no Revit; issue [#984](https://github.com/Ajmalpshaik/Heron-AI/issues/984)) - STILL OWED.** No recorded run of `updateExisting`. `create-line-style` is PROVEN at version 4, but its proof (2026-11-23, Revit 2020) made a subcategory under Reference Planes in a family; Group DY already says it ran neither `updateExisting` nor a line already drawn in the style. |
| **DL7** | select-dimensions-by-value then `OVERRIDE_GRAPHICS_IN_VIEW` red, expect_from the select | the three short dimensions red in the plan, the rest unchanged **Proof read 2026-12-03 (D2, a cloud session, no Revit; issue [#984](https://github.com/Ajmalpshaik/Heron-AI/issues/984)) - STILL OWED.** **Part answered - the select half.** `select-dimensions-by-value` matched 1 dimension within 0 to 20000 mm then 0 within 50000 to 60000 mm (*Project2*, Revit 2020, 2026-10-18). The hand-off to `OVERRIDE_GRAPHICS_IN_VIEW` and the three red dimensions in the plan never ran. |
| **DL8** | DL2 on **Revit 2020** and **2027** | the same answers. Compiled on three releases here; what Revit DOES was measured on none **Proof read 2026-12-03 (D2, a cloud session, no Revit; issue [#984](https://github.com/Ajmalpshaik/Heron-AI/issues/984)) - STILL OWED.** **Part answered.** Cards were each proved on Revit 2020, and `create-line-pattern` took a Keep and a Discard on Revit 2027 (Group EM, EM6). DL2's case as a whole has run on neither release, so there is no same answer to compare. |
| ~~**DL9**~~ | The signatures, on the owner's word only, after DL2 to DL7 | `python brain/heron_validate.py accept <fragment> --by "Ajmal PS"` for each of the eight **STRUCK 2026-12-03 (D2) - all eight cards are PROVEN and signed by Ajmal PS; nothing was run again or signed here.** `edit-text-values` (version 10, 2026-11-24), `report-spot-dimensions` (version 2, 2026-10-18), `report-keynotes` (2026-11-02), `add-datum-leaders`, `create-line-pattern`, `create-fill-pattern`, `select-dimensions-by-value` (all 2026-10-18) and `create-line-style` (version 4, 2026-11-23); `tools/check-signatures.py` lists none of them as stale. The signatures were given on each card's own proof run - DL2 to DL7 stay owed as their own rows say. |
| **DL10** | `REPORT_SPOT_DIMENSIONS` **version 2** (2026-10-15, [row 5b-483](../fragment-issues/section-5b-rows-476-500.md)): it lists every dimension, not only spots, in a new `dimensions` output. DL2 runs it with `expect: [spots, dimensions]` | `dimensionCount` 5 then 0: each plan line names the view, `Dimensions (Linear)`, the type, the value as the plan shows it (the string as `300 + 2400`) and what it measures between - a grid by its name, a wall by category and id; `spots` exactly as version 1 gave it **Proof read 2026-12-03 (D2, a cloud session, no Revit; issue [#984](https://github.com/Ajmalpshaik/Heron-AI/issues/984)) - STILL OWED.** **Part answered, on another plan.** The version 2 proof (Revit 2020, *Project2*, 2026-10-18) read 1 dimension: view *Level 1*, *Dimensions (Linear)*, the type, *reads 6000*, *between Walls 345432 / Walls 345434*, and 0 in a second view - the shape this item looks for. Not run: 5 then 0 on the scratch project, a grid named by its name, and a value shown as a string such as *300 + 2400*. |
| **DL11** | version 2 by hand on the same plan: type `EQ` over one dimension's value; then align a wall to a grid with the Align tool and close its padlock; run it again | the typed-over line reads `"EQ" TYPED OVER, measures` and the value it measures; the alignment adds no line - read `findings` for `1 lock(s) or alignment(s) left out` and record whether a view's collector returned the constraint at all, which nothing has measured **Proof read 2026-12-03 (D2, a cloud session, no Revit; issue [#984](https://github.com/Ajmalpshaik/Heron-AI/issues/984)) - STILL OWED.** No recorded run of a typed-over value or of an aligned wall's lock. |
| **DL12** | version 2, READ ONLY, on a real job's section with dimensions to grids, levels, a family and a linked wall - the owner's `4355-BHVD-3D-21P60-ST001I`, `Section-04`, which carries four (6649376 to 6649379); never written | each reference named in modeller's words: `grid 2`, `level +110.700`, the opening by family, type, Mark and id, `a face in link ...` for the linked wall **Proof read 2026-12-03 (D2, a cloud session, no Revit; issue [#984](https://github.com/Ajmalpshaik/Heron-AI/issues/984)) - STILL OWED.** Read-only on the owner's real section, which the row names; nothing records it. |
| ~~**DL13**~~ | `EDIT_TEXT_VALUES` **version 4** and `READ_ELEMENT_PARAMETERS` **version 3** (2026-10-17, [row 5b-520](../fragment-issues/section-5b-rows-501-525.md)): a note is edited through its formatted text, and `Text` on a note reads its wording. **RUN on Revit 2020, rolled back**, on the scratch copy "Heron note scratch" (Autodesk's `rst_basic_sample_project.rvt`, copied to `%TEMP%\heron-work\tn-295356`): replace, set, prefix and suffix each with a negative, the read with a negative, and the read on 109 notes through SELECT_VISIBLE_IN_VIEW. Owed: the signatures | `python brain/heron_validate.py accept edit-text-values --by "Ajmal PS"` and the same for `read-element-parameters`, from the worktree that holds the drafts (copies in `%TEMP%\heron-work\tn-295356\keep\drafts`). Read each draft first: its arrangement names `scratch-numbered-notes`, a setup step kept in that folder and never in the repository. **Superseded 2026-10-18:** these drafts were never signed - version 5 and the read's version 4 were signed and made PROVEN instead, [Group FD](group-fd.md) FD10 - **Struck 2026-10-18:** CLOSED, not passed - superseded, as it says: [Group FD](group-fd.md) FD10 signed version 5 and the read's version 4 instead (`edit-text-values` and `read-element-parameters` PROVEN). |
| **DL14** | DL3 on a numbered note, by hand: a saved scratch project, a drafting view, a note made a 1-2-3 list with Revit's own list button, one paragraph with Shift+Enter; then `EDIT_TEXT_VALUES` field Text, mode replace, through `try-once` (D-119) and Keep | the numbers 1, 2, 3 still beside every paragraph on screen, the soft line break still a line break - the second route nothing rolled back can show. Then DL2 and DL8 cover version 4 on 2024 and 2027 as they stand. **Put off 2026-10-18 by Ajmal PS to a later fragment-testing session - nothing run in Revit for it that day.** What changed since it was written: `EDIT_TEXT_VALUES` is version 5 and PROVEN ([Group FD](group-fd.md), FD10), so `try-once` refuses it (*"a tool that has been proved has nothing to try - it runs through revit_change like any other"*). The kept run goes through `revit_change` and Revit's Keep or Discard box, and its negative is a rolled-back `validate --write` on the same note - `validate --kept` reads a `try-once` record, which a PROVEN fragment never has. What this row still adds over [FD4](group-fd.md) is a note typed by hand with the editor's own numbered-list button and a Shift+Enter, the gap Group FD names. On 2024 and 2027 the wording modes go with FD8, each release an entry of `proof.releases` (D-131); neither release ships `rst_basic_sample_project.rvt` in its `Samples` folder (looked 2026-10-18), so the arrangement needs the Revit 2020 copy opened there or another model - not yet tried **Proof read 2026-12-03 (D2, a cloud session, no Revit; issue [#984](https://github.com/Ajmalpshaik/Heron-AI/issues/984)) - STILL OWED.** The row says it was put off by the owner on 2026-10-18 and nothing has run since. `EDIT_TEXT_VALUES` is now version 10 (PROVEN), and its proof is a level rename, not a note. |

**Written back 2026-11-12, read in a cloud container (no Revit) - nothing was run here.** Since this group was
written: `EDIT_TEXT_VALUES` reads PROVEN on its card, at version 9 - its `proof` block is signed by Ajmal PS,
2026-11-08, on RenameProof-rme (21,446 elements), Revit 2020, session 2672. So where this page calls a card named here
DRAFT, or says nothing has run in Revit, that was true when it was written and is out of date as a statement about the
card. Whether DL1 to DL14 were what that proof ran is NOT sorted here: for the owner.

### Ready to run (2026-12-09)

*Written by J8 in a cloud session with no Revit - nothing here has been run.* `tools/jobs/gap-fill-annotation-2026-10-12.yaml` is NOT used: two of its setup steps are the retired `select-by-categories` and its `in:` is the placeholder PROJECT-TITLE. Ask to Keep OFF except DL5, DL6, DL14; Changes ON.

**DL1 - set up by hand, Revit 2024.** *Heron Gap Fill Annotation Test* exactly as the new job file's header lists it (four notes, two reading SEE DETAIL A; a floor with three spot elevations and one spot coordinate; keynotes with one type keyed 99 99 99; four grids drawn bottom to top, bubbles at the top only; five dimensions incl. a 300 + 2400 string; *Section 1* holding nothing). Save.

**DL2, DL10 (Revit 2024) and DL8 (2020, 2027) - one batch file, once per release:**

```bash
python tools/batch-prove.py tools/jobs/j8-dl-gap-fill-annotation-2026-12-09.yaml --release 2024 --dry-run
python tools/batch-prove.py tools/jobs/j8-dl-gap-fill-annotation-2026-12-09.yaml --release 2024 --session <pid>
python tools/batch-prove.py tools/jobs/j8-dl-gap-fill-annotation-2026-12-09.yaml --release 2020 --session <pid>
python tools/batch-prove.py tools/jobs/j8-dl-gap-fill-annotation-2026-12-09.yaml --release 2027 --session <pid>
```

A card whose proof is already on that release says ALREADY (2024: `edit-text-values`, `report-keynotes`; 2020: all but those two). Run those legs by hand: take the `validate` line the 2027 dry run prints for that card, add `--session <pid>`, change its `--out` to `"%TEMP%/heron-work/j8/dl-<card>-<release>.json"`, end it `< /dev/null`.

- **Pass:** DL2's *Look for* line - text 2 then 0; spots 4 then 0; keynote `tagCount` 2 then 0 with 99 99 99 in `missingFromTable`; elbows 4 then 0; each pattern and style made then refused; dimensions 3 then 0; DL10's `dimensionCount` 5 then 0 with the string reading `300 + 2400`. The plan is unchanged after each release.
- **Fail:** any other count, or anything left on the plan.

**DL3 - by hand.** Select one SEE DETAIL A note and type: *"set the text of this note to SEE DETAIL C"*. Press **Discard** when Revit asks (Ask to Keep ON for this one). **Pass:** the preview reads exactly *SEE DETAIL C* with no stray line break at its end. **Fail:** an extra empty line under it.

**DL4.** Delete the floor under one spot elevation by hand, then type: *"list the spot dimensions in Level 1"*. **Pass:** that spot named in `onNothing`. Undo the delete afterwards.

**DL5 - kept.** Ask to Keep ON. Select the four grids and type: *"add elbows to the grid heads at the bubble end in Level 1"* - **Keep**. Then the same sentence again. **Pass:** `added` 4, then `alreadyHad` 4; each elbow can be dragged in the plan. Undo both afterwards.

**DL6 - kept.** Draw one detail line in *Heron Setout* (make the style first with Manage > Additional Settings > Line Styles if the batch rolled it back). Type: *"change the Heron Setout line style colour to 255,0,0"* - **Keep**. **Pass:** `readBack` says red and the drawn line turns red. Undo afterwards.

**DL7.** Type: *"select the dimensions under 1000 mm in Level 1 and colour them red in this view"*. Press **Discard** after looking. **Pass:** the three short dimensions red in the preview, the rest unchanged. **Fail:** a long dimension red, or none.

**DL11 - by hand.** Type `EQ` over one dimension's value; align one wall to a grid with Align and close the padlock. Then type: *"list the dimensions in Level 1"*. **Pass:** that line reads *"EQ" TYPED OVER, measures* and the value; `findings` says *1 lock(s) or alignment(s) left out* - write down whether the lock was seen at all. Undo both.

**DL12 - READ ONLY on the owner's real model.** Open `4355-BHVD-3D-21P60-ST001I`, *Section-04*. Type only: *"list the dimensions in Section-04 and what each measures between - read only, change nothing"*. **Pass:** each reference in modeller's words - `grid 2`, `level +110.700`, the opening by family, type, Mark and id, `a face in link ...`. **Fail:** a bare id where a name belongs. Never save or change this model.

**DL14 - kept, on a hand-typed list.** In a saved scratch project, drafting view: a note made a 1-2-3 list with Revit's own list button, one paragraph holding a Shift+Enter. Ask to Keep ON, select the note, type: *"in this note replace DETAIL with DET."* (a word the note holds) - **Keep**. **Pass:** 1, 2, 3 still beside every paragraph; the soft break still a line break. **Fail:** numbering lost or a soft break turned into a new numbered paragraph.
