# Needs checking — Group IG

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-10-21 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads it, so a row here is seen
> exactly as it was seen there.

## Group IG - a combined schedule column: separator between parts, edited in place, moved, read open (2026-10-21)

**Tracked as GitHub issue [#986](https://github.com/Ajmalpshaik/Heron-AI/issues/986) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

From [row 5b-1292](../fragment-issues/section-5b-rows-1276-1300.md). On 2026-10-21, Revit 2020, real project
4355-BHVD-3D-21S10-BL001A, schedule *'DUCT HEATER SCHEDULE (ROOF FLOOR)'*: Ajmal PS wanted its combined
**Size** column rebuilt from the shared parameters `Duct_Accessory_Width` and `Duct_Accessory_Height`.
Heron could only add a new combined column at the end, and that column read **"20001300x"** - the `x` after
the height, nothing between.

**What changed.** Two cards, both widened in place - no new capability, no new id:

| Card | Was | Now |
|---|---|---|
| [`ADD_SCHEDULE_COMBINED_FIELD`](../../brain/fragments/add-schedule-combined-field/fragment.yaml) (FRG-VIEW-085) | PROVEN, version 1 | **DRAFT, version 2.** `partSeparators` goes BETWEEN parts - entry 1 between parts 1 and 2 - and nothing is ever written after the last; more than N - 1 is refused. `editExisting` (optional, absent false) edits the column `columnName` names in place - same heading, same place - and refuses in words a plain column or a heading two columns share. `position` (optional, absent keep): first, last, after/before a column, or a number. With `editExisting` and no parts or separators, it moves the column. Reads back into `columnNow`; refusals in words in `refusedWhy` |
| [`REPORT_SCHEDULE_DEFINITION`](../../brain/fragments/report-schedule-definition/fragment.yaml) (FRG-VIEW-056) | PROVEN, version 2 ([Group IH](group-ih.md), filter rules - signed 2026-10-21, #721; unchanged here) | **DRAFT, version 3.** Still read only. Each combined column in `combinedFields`: heading, column number, how Revit draws it - `'[Duct_Accessory_Width]x[Duct_Accessory_Height]'` - and each part's parameter, prefix, suffix and separator after it |

**What is done and what is not.** Both compile for Revit 2020 to 2027 (`tools/check-fragments-compile.py`,
2026-10-21), and every member they add was read off the shipped assemblies for all eight releases. Their code
was run in a cloud container against stand-in types with the same member names - each separator drawn after its
part, as Revit was measured to: 19 cases passed, 7 went red on a copy writing each separator to the next part.
That proves the logic, not Revit's answer. **Nothing here has run in Revit.** Both cards are DRAFT until IG2/IG3 and IG7/IG8 pass and the owner signs; each
card's last proof - version 1 on the combined-column tool, version 2 on the report - is kept on it as a record and is stale. Until then `revit_change` refuses a kept
change from the combined-column tool (D-117); its one `try-once` and every rolled-back run still go.

**A NEW SCRATCH PROJECT, never a working model and never any 4355-\* model.** Revit 2020 first, the default
metric template, saved as *Heron Combined Column.rvt*. Four walls, Mark W1 to W4 and Comments North, East,
South, West. A Wall Schedule with the fields Type, Mark, Comments, Length; then **by hand**, in its Fields
tab, one combined column headed **Tag** made of Mark and Comments with `/` between them. Place it on a sheet
named *Heron Test Sheet*. A plain Door Schedule - no combined column - on a second sheet *Heron Test Sheet 2*.
Note the Wall Schedule's columns in order, and Tag's Edit Parameters dialog, before IG1.

The job files are [`tools/jobs/j3-ig-combined-column-revit2024-2026-12-09.yaml`](../../tools/jobs/j3-ig-combined-column-revit2024-2026-12-09.yaml) and [`j9-ig-combined-edit-revit2024-2026-12-09.yaml`](../../tools/jobs/j9-ig-combined-edit-revit2024-2026-12-09.yaml),
run with `--release 2024` (`--dry-run` reads it back and sends nothing). The first job file,
`combined-column-ig-2026-10-21.yaml`, is retired: it names the DEPRECATED card `add-schedule-combined-field` and the
DEPRECATED setup step `select-by-category-name`, so `batch-prove` refuses it. **Every run below is `validate --write` - rolled back, the model
left as it was - except IG12.**

| # | Run | Look for |
|---|---|---|
| **IG1** | *A new column, placed.* The Wall Schedule clicked on its sheet. `validate add-schedule-combined-field --write`, rolled back: columnName=HERON IG1, partFields=Mark,Comments, partSeparators=x, position=after Type (the `validate` line `--dry-run` prints for the job, with these values) | `added` 1; `columnNow` *"... / 'HERON IG1', column 2 of 6: '[Mark]x[Comments]' - added"*; nothing after Comments. **FAIL:** `x` at the end, or the column last**D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - RE-RUN ON THE MERGED CARD: `ADD_SCHEDULE_COMBINED_FIELD` is DEPRECATED (merged into `ADD_SCHEDULE_FIELDS` on 2026-11-01), so this call cannot be made as written. Its version 2 proof (signed 2026-10-22, Heron Capture Test, Revit 2020) answered the separator half - `added 1`, column 5 of 5 '[Mark]x[Model]', nothing after the last part - but never `position` (after Type). `ADD_SCHEDULE_FIELDS` version 3, where the code now lives, is PROVEN (2026-11-02) but its run had `combinedAsked false`: the combined-column path has not run there.** |
| **IG2** | *Edit in place - the D-30 positive.* The job file's `add-schedule-combined-field` job: columnName=Tag, editExisting=true, partFields=Comments,Mark, partSeparators=x | `edited` 1, `added` 0; `columnNow` *"... / 'Tag', column 5 of 5: '[Comments]x[Mark]' - was '[Mark]/[Comments]', same place"* (the *was* exactly as Tag's dialog showed). Rows read NorthxW1 and so on. Tag still the 5th column, still headed Tag, same width**D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - RE-RUN ON THE MERGED CARD: `ADD_SCHEDULE_COMBINED_FIELD` is DEPRECATED (merged into `ADD_SCHEDULE_FIELDS` on 2026-11-01), so this call cannot be made as written. The old card's version 2 proof used `editExisting` only for a refusal (`edited 0`): the edit in place, this row's positive, never ran. `ADD_SCHEDULE_FIELDS` version 3, where the code now lives, is PROVEN (2026-11-02) but its run had `combinedAsked false`: the combined-column path has not run there.** |
| **IG3** | *A plain column - the D-30 negative.* The same job's negative: columnName=Length | `edited` 0; `refusedWhy` *"'Length' is a plain column of one parameter, not a combined column ... Nothing was changed on this schedule."* Length's values the walls' lengths, as before**D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - RE-RUN ON THE MERGED CARD: `ADD_SCHEDULE_COMBINED_FIELD` is DEPRECATED (merged into `ADD_SCHEDULE_FIELDS` on 2026-11-01), so this call cannot be made as written. The refusal itself is recorded on the old card: version 2 negative, columnName=Mark, editExisting=true - *'Mark' is a plain column of one parameter, not a combined column ... Nothing was changed on this schedule*, `edited 0` (Heron Capture Test, Revit 2020, 2026-10-22). Not struck: that card no longer exists and `ADD_SCHEDULE_FIELDS` version 3, where the code now lives, is PROVEN (2026-11-02) but its run had `combinedAsked false`: the combined-column path has not run there.** |
| **IG4** | *Two columns, one heading.* In Revit, head Comments **Mark** too (Formatting tab). Then columnName=Mark, editExisting=true, partFields=Type | `refusedWhy` names columns 2 and 3 and says nothing was changed. Put the heading back after**D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - RE-RUN ON THE MERGED CARD: `ADD_SCHEDULE_COMBINED_FIELD` is DEPRECATED (merged into `ADD_SCHEDULE_FIELDS` on 2026-11-01), so this call cannot be made as written. Two columns under one heading never ran on either card. `ADD_SCHEDULE_FIELDS` version 3, where the code now lives, is PROVEN (2026-11-02) but its run had `combinedAsked false`: the combined-column path has not run there.** |
| **IG5** | *Version 1's shape.* No editExisting, columnName=HERON IG5, partFields=Mark,Comments, partSeparators=-,x | `added` 0; `refusedWhy` *"2 part(s) take 1 separator(s) ... and 2 were given"*. **FAIL:** a column drawn `[Mark]-[Comments]x`**D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - RE-RUN ON THE MERGED CARD: `ADD_SCHEDULE_COMBINED_FIELD` is DEPRECATED (merged into `ADD_SCHEDULE_FIELDS` on 2026-11-01), so this call cannot be made as written. The too-many-separators refusal never ran on either card.** |
| **IG6** | *A move.* columnName=Tag, editExisting=true, position=first, partFields and partSeparators left out | `edited` 1; `columnNow` ends *"column 1 of 5 ... moved"*; Tag's parts and `/` unchanged. Then position=after Mark on **Length**, a plain column: Length moves, still plain**D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - RE-RUN ON THE MERGED CARD: `ADD_SCHEDULE_COMBINED_FIELD` is DEPRECATED (merged into `ADD_SCHEDULE_FIELDS` on 2026-11-01), so this call cannot be made as written. A move never ran on either card.** |
| **IG7** | *The read - its positive.* `validate report-schedule-definition` (the job file's second job), the Wall Schedule | `combinedFields` one line for Tag: *"column 5: draws '[Mark]/[Comments]' - 1. Mark - prefix none, suffix none, separator after it '/'; 2. Comments - ... separator after it none"*, matching Tag's dialog field for field; first finding *"... 1 combined ..."***D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - STILL OWED: `REPORT_SCHEDULE_DEFINITION` is PROVEN at version 3, the version this row asks for (signed 2026-10-22, Heron Capture Test, Revit 2020, fingerprint current), but its recorded run read a schedule with no combined column (`combinedLines 0`): a combined column read open has not run.** |
| **IG8** | *The read - its negative.* The same, on the plain Door Schedule (*Heron Test Sheet 2*) | `combinedFields` empty, first finding *"0 combined"*, every Door Schedule column still listed**D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - STILL OWED: the version 3 proof's run read 'Level 2 WSHP Schedule', which has no combined column, and returned `combinedFields` empty with its 8 columns listed - this row's answer. Not struck: an empty answer proves nothing before IG7's positive has run on the same card (D-30), and it was not a Door Schedule.** |
| **IG9** | *A version 1 caller.* `python tools/batch-prove.py --only add-schedule-combined-field tools/jobs/reprove-refusals.yaml` - it sends neither `editExisting` nor `position` | Runs, never refused for a missing value; the binding note reads `editExisting not given - false (optional)` and `position not given - "keep", the card's own default (optional)`; the column added LAST, `-` between Mark and Comments (its spaces trimmed - row 5b-215)**D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - RE-RUN ON THE MERGED CARD: `ADD_SCHEDULE_COMBINED_FIELD` is DEPRECATED (merged into `ADD_SCHEDULE_FIELDS` on 2026-11-01), so this call cannot be made as written. The old card's version 2 proof was itself a version 1 shaped call: the binding notes read `editExisting not given - false (optional)` and `position not given - "keep", the card's own default (optional)`, `added 1`, the column last (5 of 5), the separator between the parts - the answer this row wants, on the retired card. `ADD_SCHEDULE_FIELDS` version 3, where the code now lives, is PROVEN (2026-11-02) but its run had `combinedAsked false`: the combined-column path has not run there, so this row's second half is still open there.** |
| **IG10** | IG2, IG3 and IG7 once on Revit 2024 and once on 2027 | The same answers**D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - RE-RUN ON THE MERGED CARD: IG2 and IG3 name the retired card, and neither card has a proof on Revit 2024 or 2027 (both are Revit 2020 only).** |
| **IG11** | *Routing, on the owner's PC.* `heron_lookup` *"edit the size column to use width x height"*, *"change what the combined column is made of"*, *"move this column after Equipment Tag"* | `ADD_SCHEDULE_COMBINED_FIELD` first for all three. Then the questions *"what is the size column made of"* and *"why does the size column show the x at the end"*: **never** the combined-column tool - a question answered by a write. Measured in the cloud on lexical and the trained backend without the re-ranker (row 5b-1292): the three reach it on both; on the trained one the two questions reached it too. If they still do on the PC, the owner gives a question in their own words for `REPORT_SCHEDULE_DEFINITION` *(2026-11-26: [D-201](../decisions/D-201.md) removed the re-ranker, so no re-ranked backend is owed; the PC ranks on `model`, which the cloud run above measured. Since [D-203](../decisions/D-203.md) the same day the PC ranks on `lexical`. The run on the PC stays owed.)***D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - RE-RUN ON THE MERGED CARD: the sentences this row measures moved to `ADD_SCHEDULE_FIELDS` when the card was merged, so the first tool is now that card, not `ADD_SCHEDULE_COMBINED_FIELD`. The run on the PC stays owed.** |
| **IG12** | *The owner's job - only after signing, on the working model, with Keep or Discard.* 'DUCT HEATER SCHEDULE (ROOF FLOOR)': columnName=Size, editExisting=true, partFields=Duct_Accessory_Width,Duct_Accessory_Height, partSeparators=x. Then `REPORT_SCHEDULE_DEFINITION` on it | Size reads 2000x1300 in the same place; the report draws `'[Duct_Accessory_Width]x[Duct_Accessory_Height]'`. The column version 1 added at the end - remove it with `REMOVE_SCHEDULE_FIELDS`, the modeller's call**D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - RE-RUN ON THE MERGED CARD: the owner's job names the retired card; it runs on `ADD_SCHEDULE_FIELDS`, after the combined path is proved there.** |

**Then sign** `add-schedule-combined-field` on IG2/IG3 and `report-schedule-definition` on IG7/IG8. **One signature covers the report card's code as it stands**, version 2's filter rules and version 3's combined columns alike - version 2's own proof (Group IH, 2026-10-21) is stale once this merges - so read [Group IH](group-ih.md)'s report rows on the same run before it is signed. Ajmal PS
says whether each goes back to PROVEN.

**Written back 2026-11-12, read in a cloud container (no Revit) - nothing was run here.** Since this group was
written: `REPORT_SCHEDULE_DEFINITION` reads PROVEN on its card, at version 3 - its `proof` block is signed by Ajmal
PS, 2026-10-22, on Heron Capture Test (21,317 elements), Revit 2020, session 60544. Of the other cards this group
names: `ADD_SCHEDULE_COMBINED_FIELD` is DEPRECATED, superseded by `ADD_SCHEDULE_FIELDS`. So where this page calls a
card named here DRAFT, or says nothing has run in Revit, that was true when it was written and is out of date as a
statement about the card. Whether IG1 to IG12 were what that proof ran is NOT sorted here: for the owner.

### Ready to run (2026-12-09)

Written 2026-12-09 in a cloud session with no Revit - **nothing here was run, nothing is a result.** Owed on
main: IG1-IG12 (none struck). `ADD_SCHEDULE_COMBINED_FIELD` is retired, so every row runs on
`ADD_SCHEDULE_FIELDS` (`add-schedule-fields`), where its code now lives. Both cards are PROVEN on Revit 2020,
so `batch-prove` says ALREADY there: every Revit 2020 row is by hand. Only IG10's Revit 2024 IG2/IG3 is a job
file. `tools/jobs/combined-column-ig-2026-10-21.yaml` no longer runs (retired card and setup step).

**Before you start.** Build the rig above IG1 in Revit 2020 (*Heron Combined Column*). Command lines run in Git
Bash from the Heron folder, after **Free this model** on the ribbon if the chat used Heron in the last three
minutes. Paste these lines once:

```bash
export HERON_CLIENT_ID=j9-ig M="Heron Combined Column"; mkdir -p "$TEMP/heron-work/j9"
F() { python mcp/client/heron_bridge_client.py fragment --in "$M" "$@" < /dev/null; }
```

`F add-schedule-fields --write ...` is rolled back - nothing is kept. Click the Wall Schedule on *Heron Test
Sheet* first; the binding note must read *elements from the selection (N)* with the N you clicked.

- **IG1** - schedule clicked: `F add-schedule-fields --write --set "columnName=HERON IG1" --set
  partFields=Mark,Comments --set partSeparators=x --set "position=after Type"`. PASS: `added` 1, `columnNow`
  *'HERON IG1', column 2 of 6: '[Mark]x[Comments]' - added*. FAIL: an x after Comments, or the column last.
- **IG2 and IG3** - one line, both legs, rolled back: `python mcp/client/heron_bridge_client.py validate --in
  "$M" --out "$TEMP/heron-work/j9/ig2.json" --write --setup filter-elements-by-category --setup set-selection
  --set "categoryName=Schedule Graphics" --set "inViewOnly=Heron Test Sheet" --set columnName=Tag --set
  editExisting=true --set partFields=Comments,Mark --set partSeparators=x --negative-set "categoryName=Schedule
  Graphics" --negative-set "inViewOnly=Heron Test Sheet" --negative-set columnName=Length --negative-set
  editExisting=true --negative-set partFields=Comments,Mark --negative-set partSeparators=x add-schedule-fields`.
  PASS: positive `edited` 1, `added` 0, *'Tag', column 5 of 5: '[Comments]x[Mark]' - was '[Mark]/[Comments]',
  same place*; negative `edited` 0, *'Length' is a plain column ... Nothing was changed*. FAIL: Tag moved or
  renamed, or Length touched.
- **IG4** - in Revit head Comments **Mark** too (Formatting tab), schedule clicked: `F add-schedule-fields
  --write --set columnName=Mark --set editExisting=true --set partFields=Type`. PASS: `refusedWhy` names
  columns 2 and 3 and says nothing was changed. FAIL: either column edited. Put the heading back after.
- **IG5** - `F add-schedule-fields --write --set "columnName=HERON IG5" --set partFields=Mark,Comments --set
  "partSeparators=-,x"`. PASS: `added` 0, *2 part(s) take 1 separator(s) ... and 2 were given*. FAIL: a column
  drawn `[Mark]-[Comments]x`.
- **IG6** - `F add-schedule-fields --write --set columnName=Tag --set editExisting=true --set position=first`,
  then `F add-schedule-fields --write --set columnName=Length --set editExisting=true --set "position=after
  Mark"`. PASS: first `edited` 1, *column 1 of 5 ... moved*, Tag's parts and `/` unchanged; second, Length
  moved and still plain. FAIL: parts changed by a move, or Length turned into a combined column.
- **IG7** - Wall Schedule clicked: `F report-schedule-definition`. PASS: `combinedFields` *column 5: draws
  '[Mark]/[Comments]' - 1. Mark ... separator after it '/'; 2. Comments ... none*, matching Tag's Edit
  Parameters dialog; first finding *... 1 combined ...*. FAIL: no combined line, or a part or separator wrong.
- **IG8** - click the Door Schedule on *Heron Test Sheet 2*: `F report-schedule-definition`. PASS:
  `combinedFields` empty, *0 combined*, every Door Schedule column listed. FAIL: a combined column reported.
- **IG9** - a version 1 shaped call, schedule clicked: `F add-schedule-fields --write --set "columnName=AJ
  Combined" --set partFields=Mark,Comments --set "partSeparators= - "`. PASS: binding note *editExisting not
  given - false (optional)* and *position not given - "keep" ...*; the column added LAST, `-` between Mark and
  Comments. FAIL: refused for a missing value, or a separator after the last part.
- **IG10** - Revit 2024: open the rig in 2024, Save As *Heron Combined Column 2024*, then `python
  tools/batch-prove.py tools/jobs/j9-ig-combined-edit-revit2024-2026-12-09.yaml --release 2024 --session <pid>`
  (IG2/IG3). IG7 on 2024: in that copy, `M="Heron Combined Column 2024"`, Wall Schedule clicked, `F
  report-schedule-definition` - the same answer as IG7. **Revit 2027 half: not ready** - Revit 2027 is not on the
  owner's PC as recorded on 2026-12-03.
- **IG11** - in a chat in the Heron folder, no Revit needed: ask it to run `heron_lookup` on *"edit the size
  column to use width x height"*, *"change what the combined column is made of"*, *"move this column after
  Equipment Tag"*, then on *"what is the size column made of"* and *"why does the size column show the x at
  the end"*. PASS: `ADD_SCHEDULE_FIELDS` first for the three; for the two questions never a card that changes
  the model. FAIL: a write first for a question - give a question in your own words for
  `REPORT_SCHEDULE_DEFINITION`.
- **IG12** - the owner's job, only after IG2 and IG3 pass: on 4355-BHVD-3D-21S10-BL001A, 'DUCT HEATER SCHEDULE
  (ROOF FLOOR)' clicked, in the chat: *"rebuild the Size column of this schedule from Duct_Accessory_Width and
  Duct_Accessory_Height with x between, same place"* - look, then Keep or Discard; then *"what is the Size
  column made of"*. PASS: Size reads 2000x1300 in the same place; the report draws
  *'[Duct_Accessory_Width]x[Duct_Accessory_Height]'*. Removing version 1's extra column is your call.

**Also prepared the same day by session J3** (merged from `main`; both kept - where the two differ, use one way per check, not both, since a run record is one per card and release):

Prepared in a cloud session with no Revit (session J3); nothing below has been run. Issue #907, row 5b-1292.
The combined-column code now lives in `ADD_SCHEDULE_FIELDS` v3 (PROVEN 2026-11-02, P1102 MEP, Revit 2020, with
`combinedAsked false`); `REPORT_SCHEDULE_DEFINITION` v3 is PROVEN on Revit 2020 too. So a plain batch says
ALREADY, and `combined-column-ig-2026-10-21.yaml` names the retired card and the retired setup step
`select-by-category-name` - do not run it. The model is the *Heron Combined Column* scratch project above, built
on the release you run. Changes on, *Ask to Keep* off; every run rolled back except IG12. `$env:HERON_CLIENT_ID="heron-pc"`.

**Revit 2020 - IG2/IG3 and IG7/IG8, by hand** (fragment name LAST):

- IG2 positive, IG3 negative:
  `python mcp/client/heron_bridge_client.py validate --in "Heron Combined Column" --out "%TEMP%\heron-work\j3\ig2.json" --write --setup filter-elements-by-category --setup set-selection --set "categoryName=Schedule Graphics" --set "inViewOnly=Heron Test Sheet" --set columnName=Tag --set editExisting=true --set partFields=Comments,Mark --set partSeparators=x --negative-set "categoryName=Schedule Graphics" --negative-set "inViewOnly=Heron Test Sheet" --negative-set columnName=Length --negative-set editExisting=true --negative-set partFields=Comments,Mark --negative-set partSeparators=x add-schedule-fields`
  Pass: IG2's and IG3's *Look for* above (`edited` 1, `'[Comments]x[Mark]' - was '[Mark]/[Comments]', same
  place`; then `edited` 0 and the plain-column refusal). Fail: an `x` after the last part, the column moved.
- IG7 positive, IG8 negative:
  `python mcp/client/heron_bridge_client.py validate --in "Heron Combined Column" --out "%TEMP%\heron-work\j3\ig7.json" --setup filter-elements-by-category --setup set-selection --set "categoryName=Schedule Graphics" --set "inViewOnly=Heron Test Sheet" --negative-set "categoryName=Schedule Graphics" --negative-set "inViewOnly=Heron Test Sheet 2" report-schedule-definition`
  Pass: IG7 and IG8 as written above. Fail: Tag not read open, or a combined column found on the Door Schedule.
- IG1, IG4, IG5, IG6: the IG2 line with that row's values in `--set` (IG1 `columnName=HERON IG1`,
  `partFields=Mark,Comments`, `partSeparators=x`, `position=after Type`, no `editExisting`).

**Revit 2024 - IG10** (IG2, IG3, IG7 on another release, D-131): open the same project built in Revit 2024, then
`python tools/batch-prove.py tools/jobs/j3-ig-combined-column-revit2024-2026-12-09.yaml --release 2024 --session <pid>`.
Its dry run here, 2026-12-09: *"2 job(s): 2 WOULD RUN"*. Revit 2027 is not on the owner's PC: NOT RUN there.

**IG11 - routing, in a chat on the PC.** Type *"edit the size column to use width x height"*, *"what is the size
column made of"* and *"why does the size column show the x at the end"*, one at a time, and read which tool the
chat names. Pass: the first reaches `ADD_SCHEDULE_FIELDS`; the two questions reach a read, never a write.

**IG12 - the owner's job**, only after IG2/IG3 pass on Revit 2020: on the working model with Keep or Discard, as
the row says. Not prepared further here.
