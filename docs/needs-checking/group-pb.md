# Needs checking — Group PB

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone. **The
> register's rules, and every group's place in it, are on that page.** A new row for this group goes in
> this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads it back
> into the register for every tool that reads it, so a row here is seen exactly as it was seen there.

## Group PB - four family-editor tools repaired from issue #1111: divided-surface counts under Revit's own names, a loop that crosses itself, and lists no longer printed twice - DRAFT until proved (2026-11-21)

**Tracked as GitHub issue [#1163](https://github.com/Ajmalpshaik/Heron-AI/issues/1163) since 2026-11-21** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** on 2026-11-21 the coordinating session gave one cloud session the family-editor issues
[#944](https://github.com/Ajmalpshaik/Heron-AI/issues/944), [#945](https://github.com/Ajmalpshaik/Heron-AI/issues/945),
[#1111](https://github.com/Ajmalpshaik/Heron-AI/issues/1111) and [#1029](https://github.com/Ajmalpshaik/Heron-AI/issues/1029).
What needed no Revit was #1111's three rows; the rest of #944 and #945, and #1029's fix, already wait on
[Group OT](group-ot.md). With the owner's standing word that a real defect in a PROVEN tool is fixed even
though the tool goes back to DRAFT, each tool below was changed in its C#, its version raised, and set to
DRAFT; each keeps its old proof block as the record of what it proved ([D-30](../DECISIONS.md)).

| Tool | Was | Now | Row | Checks |
|---|---|---|---|---|
| [`report-divided-surfaces`](../../brain/fragments/report-divided-surfaces/fragment.yaml) (`REPORT_DIVIDED_SURFACES`) | PROVEN v2 | DRAFT v3 | [5b-1908](../fragment-issues/row-5b-1908.md), [5b-1911](../fragment-issues/row-5b-1911.md) | PB1, PB2 |
| [`set-divided-surface-layout`](../../brain/fragments/set-divided-surface-layout/fragment.yaml) (`SET_DIVIDED_SURFACE_LAYOUT`) | PROVEN v1 | DRAFT v2 | [5b-1908](../fragment-issues/row-5b-1908.md) | PB3, PB4 |
| [`create-family-forms`](../../brain/fragments/create-family-forms/fragment.yaml) (`CREATE_FAMILY_FORMS`) | DRAFT v4 | DRAFT v5 | [5b-1921](../fragment-issues/row-5b-1921.md) | PB5, PB6 (and OT1, OT2) |
| [`report-family-forms`](../../brain/fragments/report-family-forms/fragment.yaml) (`REPORT_FAMILY_FORMS`) | DRAFT v6 | DRAFT v7 | [5b-1911](../fragment-issues/row-5b-1911.md) | PB7, PB8 (and OT3, OT4) |

Every tool compiles on every release it claims, 2020 to 2027 (`tools/check-fragments-compile.py`, in a cloud
container, 2026-11-21). **None of it has run in Revit.** Each tool's own `tests/cases.yaml` holds the same cases
written out in full, marked NOT RUN. `CREATE_FAMILY_FORMS`'s new check was run off Revit on its own arithmetic -
the card's own side-against-side functions, copied into a console program in the session's scratch folder: a
figure-of-eight, a five-point star, a bow-tie touching at one corner and an arc written the wrong way round so
that it runs across the side opposite it were refused (an arc that only meets its own neighbours is no crossing,
and passes); a rectangle, an L, a hexagon, a slot of two arcs and a circle passed. That is a check of the arithmetic,
not of Revit.

**The models - Heron builds them, on Revit 2020 first, and none is the owner's own work.** PB1 to PB4 in a
scratch family from `Metric Mass.rft`, saved under `%TEMP%\heron-work\pb`; PB5 to PB8 in a scratch family from
`Metric Generic Model.rft` - Group OT's OT2 and OT3 family serves. Every run is ROLLED BACK unless its row says
KEPT. While a tool is DRAFT, `revit_change` refuses it ([D-117](../decisions/D-117.md)): each is run through the
proving client - a preview, or the try-once with the owner's Keep. `REPORT_DIVIDED_SURFACES` and
`REPORT_FAMILY_FORMS` are READ tools, so `revit_read` runs them.

### The repaired tools

**Matched to the recorded proofs, 2026-12-03 (session R5, a cloud session with no Revit; issue #1163).** Each item below was read against its card as `main` (e6d56b1) holds it, and is struck only where a recorded run did the item's own case - positive and negative - or where the item says it is answered another way. Nothing was run on a model; no card, no proof and no signature was changed. Struck: PB3 and PB4 (recorded in Group PQ's PQ8, Revit 2020, 2026-11-23), PB5, PB6 and PB8 (their results are written below and the cards are unchanged since). Re-run on the card's current version: PB1 and PB2 (`report-divided-surfaces` is now version 4). PB7 stays owed.

| ID | Do this | Pass looks like |
|---|---|---|
| **PB1** | *`REPORT_DIVIDED_SURFACES` v3 positive, row 5b-1908.* A Mass family, a 3000 x 2000 x 2500 mm box, its top face divided by `DIVIDE_FAMILY_SURFACE` with `uGrid=20 vGrid=4` (row 5b-303's arrangement, OT17's); then this tool, `withNodes` false | The surface's line reads *"U rule FixedNumber 20, Center, V rule FixedNumber 4, Center, Revit counts N U-gridlines and M V-gridlines"* - N and M what the surface's Properties show - and no count in brackets beside a rule; a finding names NEEDS-CHECKING BV21. The line is in `divided` and `findings` and **not a third time** as a numbered list under `report` (row 5b-1911). **RECORD by eye which rule made which lines** - BV21's question, asked again **Proof read 2026-12-03 (R5, a cloud session, no Revit) - RE-RUN ON NEW VERSION.** `report-divided-surfaces` is now DRAFT version 4 (D-64, row 5b-1909, 2026-11-21 - after this group was written); its only proof is version 2's (2026-11-02, Revit 2024). Group PQ's PQ8 ran `divide-family-surface` and `set-divided-surface-layout` on Revit 2020, not this read. **Proof read 2026-12-09 (A17, a cloud session, no Revit) - STILL OWED, answered in part.** `report-divided-surfaces` is now PROVEN at version 4 (signed 2026-12-05, Revit 2024, *S1205N Mass*): its positive read one surface as *"U rule FixedNumber 4, Center, V rule FixedNumber 3, Center, Revit counts 6 U-gridlines and 7 V-gridlines"* - no count in brackets, the BV21 finding (*"Which rule makes which gridlines is not settled ..."*) among `findings`, and no numbered list beside `divided` and `findings`. Not on record: this item's uGrid 20 / vGrid 4 surface, and N and M compared with the surface's Properties. Not struck. |
| ~~**PB2**~~ | *`REPORT_DIVIDED_SURFACES` v3 negative.* A new scratch project with no mass in it | `divided` empty, `surfaceCount` 0; the finding says 0 surfaces and 0 paths, and no finding names BV21 **Proof read 2026-12-03 (R5, a cloud session, no Revit) - RE-RUN ON NEW VERSION.** Same: `report-divided-surfaces` is DRAFT version 4, with no run since version 2. **Proof read 2026-12-09 (A17, a cloud session, no Revit) - PASSED - matched to a recorded run; nothing was run again.** `report-divided-surfaces` version 4's proof (`brain/fragments/report-divided-surfaces/fragment.yaml`, `proof:`, signed 2026-12-05, Revit 2024, session 9636): its negative, *S1205N Empty Mass* (an empty Mass family, where this item said a project), returned `divided` empty, `surfaceCount` 0, `pathCount` 0 and ONE finding, *"0 divided surface(s) and 0 divided path(s) read ..."* - so no finding names BV21. Every part of the pass line holds, on the card's current version. |
| ~~**PB3**~~ | *`SET_DIVIDED_SURFACE_LAYOUT` v2 positive, row 5b-1908.* PB1's family, `surfaceLayout` *"u number=20; v layout=number; v number=4"* - then again with *"u number=8; v number=6"*, so the counts move | `readBack`'s *"U grid: ..."* and *"V grid: ..."* rows end at each grid's own parts, with no gridline count in them; a row of its own reads *"Revit counts: U-gridlines A before, B now; V-gridlines C before, D now"*, A to D what Revit reports; the finding names BV21. Nothing refused or rolled back over a count **Proof read 2026-12-03 (R5, a cloud session, no Revit) - PASSED - matched 2026-12-03 (R5, a cloud session, no Revit) to a recorded run; nothing was run again.** `set-divided-surface-layout` is PROVEN at version 2 (signed by Ajmal PS 2026-11-23; Revit 2020, *PQ Box 2020*, session 35712 - Group PQ's PQ8 names PB3 and PB4): `u number=8; v number=6` applied 2, the readBack's *"U grid ... number 8 (asked, was 20)"* and *"V grid ... number 6 (asked, was 4)"* with no gridline count in them, and the row *"Revit counts: U-gridlines 7 before, 9 now; V-gridlines 23 before, 11 now"*. The first request (20 / 4) is the surface's own division by `divide-family-surface`, not a call of this card. |
| ~~**PB4**~~ | *`SET_DIVIDED_SURFACE_LAYOUT` v2 negative.* The same request with `dividedSurface` the box form's id | Refused naming the form as the one the surface is on, *"not the divided surface itself"*; nothing changed; `readBack` empty **Proof read 2026-12-03 (R5, a cloud session, no Revit) - PASSED - matched 2026-12-03 (R5, a cloud session, no Revit) to a recorded run; nothing was run again.** The same proof (Revit 2020, *PQ Box 2020*, 2026-11-23): `dividedSurface` the box form's id, `surfaceLayout=u number=8; v number=6` - `refused` *"... is form 30830, which the surface is on - not the divided surface itself ... Nothing was changed"*, `applied 0`, `readBack` empty. |
| ~~**PB5**~~ | *`CREATE_FAMILY_FORMS` v5 positive, row 5b-1921.* One call, two extrusion rows on *Ref. Level*: an L outline `0,0; 600,0; 600,200; 200,200; 200,500; 0,500`, and a slot `kind=extrusion workPlane=Ref. Level profile=0,1000; 600,1000; arc 700,1100 600,1200; 0,1200; arc -100,1100 0,1000 startMm=0 endMm=100 solid=true` (every row names its `kind`, `workPlane`, `startMm`, `endMm` and `solid` - a row with only `profile` cannot be sent, row 5b-1973) | `formCount` 2, both made and read back as version 4 would - neither refused as crossing itself **Proof read 2026-12-03 (R5, a cloud session, no Revit) - PASSED - matched 2026-12-03 (R5, a cloud session, no Revit) to the result written below; nothing was run again.** Revit 2020, *fp-scratch*, 2026-11-23, kept by the owner; `create-family-forms` is still version 5 and PROVEN (the same run). |
| ~~**PB6**~~ | *`CREATE_FAMILY_FORMS` v5 negative.* One extrusion row whose profile is a figure-of-eight with area, `0,0; 400,400; 400,0; 0,200` (sides 1 and 3 cross near 133,133; a symmetric one such as `0,0; 400,400; 400,0; 0,400` has no area and the older area check refuses it first) | Refused before anything is made: the row, *"the profile crosses or touches itself"*, side 1 (from 0,0) and side 3 (from 400,0) named; the family's form count unchanged. Version 4 sent it to Revit - **RECORD Revit's own message for it**, if an earlier run of that version is still to hand, beside this run **Proof read 2026-12-03 (R5, a cloud session, no Revit) - PASSED - matched 2026-12-03 (R5, a cloud session, no Revit) to the result written below; nothing was run again.** Revit 2020, *fp-scratch*, 2026-11-23; `create-family-forms` is still version 5 and PROVEN. |
| **PB7** | *`REPORT_FAMILY_FORMS` v7 positive, row 5b-1911.* OT3's family of more than 60 forms; `which` = 20 of its form ids; then OT3's family with 70 detail lines in its *Ref. Level* view, `which="detail line"` | The first call: `formCount` 20, the twenty described, `elements` 20, and **no numbered list under `parts`, `ids` or `words`** - each typed id appears in `formList` alone. The second: `twoDCount` 70, `twoDList` 60 rows then ONE row *"and 10 more 2D element(s) ..."* naming those 10 ids; `elements` 70 **Proof read 2026-12-03 (R5, a cloud session, no Revit) - STILL OWED.** Already written below as NOT RUN. `report-family-forms` is still version 7 and PROVEN, but its proof's positive was OT3's `which=solid` (74 forms), not the 20-id call or the 70 detail lines. **Proof read 2026-12-09 (A17, a cloud session, no Revit) - STILL OWED.** `report-family-forms` is now PROVEN at version 8 (signed 2026-12-04, Revit 2020, *qs-free*); its positive read 6 forms and 1 2D element, not the 20-id call or the 70 detail lines. Version 8 changed only the volume of a joined or cut solid, so this item is asked of it unchanged. |
| ~~**PB8**~~ | *`REPORT_FAMILY_FORMS` v7 negative.* The same family, `which="123456"` - an element number, not a long id | Refused, *"Nothing was read. "123456" is not an id in this family - that is an element number ..."*; `elements` 0. The refusal is in `refused` and `findings` and **not a third time** as a numbered list under `problems` **Proof read 2026-12-03 (R5, a cloud session, no Revit) - PASSED - matched 2026-12-03 (R5, a cloud session, no Revit) to the result written below; nothing was run again.** Revit 2020, *fp-scratch*, 2026-11-23; `report-family-forms` is still version 7 and PROVEN, its negative being this one (`which=123456`). |

**Signing, once PB1 to PB8 pass** (and OT1 to OT4 for the two form tools): each tool's proof is written by
`tools/batch-prove.py` with the owner, and `heron-status` set to PROVEN in the same change - never by a session,
and never on a working model.

### Ready to run (2026-12-09)

Written 2026-12-09 by session J20, a cloud session with **no Revit - nothing below has run.** Both cards are PROVEN,
so `batch-prove` answers `ALREADY` on the release each was proved on; each job runs on the OTHER release with
`--release` (D-131).

**PB1 - Revit 2020** (`report-divided-surfaces` v4 is PROVEN on 2024). Copy Revit 2020's own `Mass\M_Box.rfa` and
`Lighting\...\M_Downlight - Recessed Can.rfa` to `%TEMP%\heron-work\j20\` as `P1102 Box.rfa` and
`P1102 Light24.rfa`, and open both in **Revit 2020** (the copies the 2024 run used may have been saved by Revit 2024).
The box's form id in the file, `bcb0b59e-...-0000786e`, is the library file's own; if the dry run or the run says
it is not there, read it in the chat (*"list the forms in this family"*) and type it into the job file.

```text
python tools/batch-prove.py tools/jobs/pb-pk-p1102-box-revit2024-2026-11-21.yaml --release 2020 --only report-divided-surfaces --dry-run
python tools/batch-prove.py tools/jobs/pb-pk-p1102-box-revit2024-2026-11-21.yaml --release 2020 --only report-divided-surfaces --session <pid>
```

Pass: P1102 Light24 `divided` empty, `surfaceCount` 0; P1102 Box `surfaceCount` 1, the line *"U rule FixedNumber 20,
..., V rule FixedNumber 4, ..., Revit counts N U-gridlines and M V-gridlines"*, no count in brackets, a BV21 finding,
the line not a third time under `report`. Write N and M down.

**PB1's look - the chat, P1102 Box in front:** *"Divide the top face of the box form uGrid 20 and vGrid 4, no
pattern."* Press **Keep**. Then *"Report the divided surfaces in this family, without nodes."* Click the divided
surface and read its Properties: **N and M in the answer must match** the U and V gridline counts Revit shows, and
write down which rule made which lines (BV21's question). Then **Undo** once and check the family holds no divided
surface. Fail: N or M differ from Properties.

**PB7 - Revit 2024** (`report-family-forms` v8 is PROVEN on 2020). Copy Group PB's `fp-scratch` family
(`%TEMP%\heron-work\fam-prove`, 74 forms) to `%TEMP%\heron-work\j20\fp-scratch-2024.rfa` and open the copy in
Revit 2024. Write down how many 2D elements it already holds. Then, second call first:

```text
python tools/batch-prove.py tools/jobs/j20-pb7b-family-forms-detail-lines-revit2024-2026-12-09.yaml --release 2024 --session <pid>
```

Pass: `which=123456` refused, `elements` 0; `which=detail line` - `twoDCount` 70 (plus the count written down),
`twoDList` 60 rows then ONE *"and 10 more 2D element(s) ..."* row naming 10 ids; no numbered list under `parts`,
`ids` or `words`. The 70 lines are drawn inside the rolled-back run; afterwards the family holds none of them.

First call: in the chat, *"List the solid forms in this family"* and copy **twenty** long ids into
`tools/jobs/j20-pb7a-family-forms-twenty-ids-revit2024-2026-12-09.yaml` in place of `FILL IN` (its dry run refuses
until then). Read PB7b's draft, then:

```text
python tools/batch-prove.py tools/jobs/j20-pb7a-family-forms-twenty-ids-revit2024-2026-12-09.yaml --release 2024 --replace --session <pid>
```

Pass: `formCount` 20, `elements` 20, each typed id in `formList` alone, no numbered list under `parts`, `ids` or `words`.

### Results, 2026-11-23 - Revit 2020, session 35764, scratch family `fp-scratch` (Metric Mechanical Equipment, `%TEMP%\heron-work\fam-prove`)

| Row | Result |
|---|---|
| PB5 | **PASS.** Run once through `try-once` and KEPT by the owner (D-119/D-120), in one call of 74 rows: the L outline read back X 0 to 600, Y 0 to 500, Z 0 to 100 mm, 18 L; the slot X -100 to 700, Y 1000 to 1200, 15.141 L - neither refused as crossing itself. The same call made OT2's ring (one form, 1 outline and 1 hole) and OT3's 70 boxes |
| PB6 | **PASS.** `validate --write --kept`, the figure-of-eight `0,3000; 400,3400; 400,3000; 0,3200`: `formCount` 0, refused *"Row 1: the profile crosses or touches itself - its side 1 (from 0,3000) and side 3 (from 400,3000) meet ..."*; rolled back |
| PB7 | NOT RUN - the proof's positive was OT3 (`which=solid`, below); PB7's 20-id call and its 70 detail lines are still owed |
| PB8 | **PASS.** `which=123456`: `formCount` 0, `elements` 0, refused *"Nothing was read. "123456" is not an id in this family - that is an element number ..."* |

**Signed on the owner's word, 2026-11-23, before PB1-PB4 and PB7 ran** - Ajmal PS chose to prove and sign
`CREATE_FAMILY_FORMS` and `REPORT_FAMILY_FORMS` now so a family build could go ahead; each proof is D-30's two legs
above. PB1-PB4 are other tools and still owed; PB7 is still owed against `REPORT_FAMILY_FORMS` v7.
