# Needs checking — Group KK

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-11-01 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads it, so a row here is seen
> exactly as it was seen there.

## Group KK - the schedule settings Heron could not set: a column's units, min/max, multiple-values text and font; footers, blank lines, per-level sorting and the grand total title; column order and insert; the schedule's own switches; header groups; more kinds of schedule; key rows; split schedules (2026-11-01)

**Tracked as GitHub issue [#907](https://github.com/Ajmalpshaik/Heron-AI/issues/907) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

Asked for by Ajmal PS on 2026-11-01, after Heron could not set the Length column of a duct length schedule to
metres on his Revit 2020 job model ([FRAGMENT-ISSUES row 5b-1367](../fragment-issues/section-5b-rows-1351-1375.md)).
The research - where each setting lives in the Revit API, on which release, and the four settings checked and
not built - is [`docs/work-notes/investigations/2026-11-01-schedule-settings.md`](../work-notes/investigations/2026-11-01-schedule-settings.md).

| What | Where | What it does |
|---|---|---|
| `SET_SCHEDULE_APPEARANCE` v5 (on main's v4, which merged `SET_SCHEDULE_FIELD_TOTALS` into it) | [`brain/fragments/set-schedule-appearance`](../../brain/fragments/set-schedule-appearance/fragment.yaml) | A column's own units (`units`, item 1), its multiple-values text (`multipleValues`, item 3, Revit 2022 on), its font override (`cellStyle`, item 4), and its `calculation`: totals, minimum, maximum, minimum and maximum, none (item 2) |
| `SET_SCHEDULE_SORT_GROUP` v2 (was PROVEN) | [`brain/fragments/set-schedule-sort-group`](../../brain/fragments/set-schedule-sort-group/fragment.yaml) | Footer title and count, blank line, per-level settings, grand total title and count (items 5-8) |
| `ADD_SCHEDULE_FIELDS` v3 (on main's v2, which merged `ADD_SCHEDULE_COMBINED_FIELD` into it) | [`brain/fragments/add-schedule-fields`](../../brain/fragments/add-schedule-fields/fragment.yaml) | `position`: a column put in at a place (item 9) |
| `SET_SCHEDULE_FIELD_ORDER` (new) | [`brain/fragments/set-schedule-field-order`](../../brain/fragments/set-schedule-field-order/fragment.yaml) | The columns' order, whole or partial, or one column moved (item 9) |
| `SET_SCHEDULE_OPTIONS` (new) | [`brain/fragments/set-schedule-options`](../../brain/fragments/set-schedule-options/fragment.yaml) | Show title, headers, grid lines, text types, striped rows, row height, elements in links, filter by sheet, embedded schedule (items 10-13, 15) |
| `GROUP_SCHEDULE_HEADERS` (new) | [`brain/fragments/group-schedule-headers`](../../brain/fragments/group-schedule-headers/fragment.yaml) | Group or ungroup column headings under a caption (item 14) |
| `CREATE_SCHEDULE` v3 (on main's v2, which merged `CREATE_SHEET_LIST` and `CREATE_KEY_SCHEDULE` into it) | [`brain/fragments/create-schedule`](../../brain/fragments/create-schedule/fragment.yaml) | `listKind` widened: material takeoff, note block, revision schedule, keynote legend; `areaScheme`, `noteBlockFamily` (item 15) |
| `ADD_KEY_SCHEDULE_ROWS` (new) | [`brain/fragments/add-key-schedule-rows`](../../brain/fragments/add-key-schedule-rows/fragment.yaml) | New keys in a key schedule, by Key Name (item 16) |
| `PLACE_VIEW_ON_SHEET` v5 (on main's v4, which merged `PLACE_SCHEDULE_ON_SHEET` into it) | [`brain/fragments/place-view-on-sheet`](../../brain/fragments/place-view-on-sheet/fragment.yaml) | `splitInto`, `segment`: split a schedule and place its segments (item 17, Revit 2022 on) |

**What is done and what is not.** All nine compile for all eight releases, 2020 to 2027
(`tools/check-fragments-compile.py`, 2026-11-01), and every Revit member they call was read off the shipped
assemblies of all eight (`tools/api-surface --members`). A member missing from a release is reached by name at
run time and refused on that release in plain words. **Nothing here has run in Revit.** All nine cards are DRAFT.
Main's PR #777 had already made four of the widened cards DRAFT when it merged the duplicates into them; this
change returns one more, `SET_SCHEDULE_SORT_GROUP`, from PROVEN to DRAFT. The old proofs are kept on the cards
as records, and `revit_change` refuses a DRAFT until it is proved here and signed.

**The models - five scratch projects, never a 4355-* job model.** Each job file builds its own from Revit 2020's
default metric template and says how, so their schedule names cannot clash: `Heron Schedules KF Appearance`,
`... KF Sorting`, `... KF Options`, `... KF Kinds`, `... KF Fields`. For the rows marked *2021*, *2022*, *2023* or
*2024 or later*, a copy of the same project saved in that release. Every job file reads back with `--dry-run`
and sends nothing. Proving waits for Ajmal PS's word.

| Job file | Rows |
|---|---|
| [`tools/jobs/schedule-settings-appearance-scratch-2026-11-01.yaml`](../../tools/jobs/schedule-settings-appearance-scratch-2026-11-01.yaml) | KK1-KK6 |
| [`tools/jobs/schedule-settings-sorting-scratch-2026-11-01.yaml`](../../tools/jobs/schedule-settings-sorting-scratch-2026-11-01.yaml) | KK7-KK14 |
| [`tools/jobs/schedule-settings-fields-scratch-2026-11-01.yaml`](../../tools/jobs/schedule-settings-fields-scratch-2026-11-01.yaml) | KK15-KK22 |
| [`tools/jobs/schedule-settings-options-scratch-2026-11-01.yaml`](../../tools/jobs/schedule-settings-options-scratch-2026-11-01.yaml) | KK23-KK30 |
| [`tools/jobs/schedule-settings-kinds-scratch-2026-11-01.yaml`](../../tools/jobs/schedule-settings-kinds-scratch-2026-11-01.yaml) | KK31-KK37 |

| # | Run | Look for |
|---|---|---|
| **KK1** | *A column's own units - Ajmal PS's request.* The appearance job's units leg | Positive: `appliedAppearance` on both schedules reading *units project settings (Millimeters (mm), ...) -> Meters (m), 2 decimal places*; kept by hand, Formatting - Length - Field Format shows Use project settings unticked, Meters, 2 decimal places, symbol m. **Negative:** fieldName *Type*: refused *not a number with units*, `appliedAppearance` empty**D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - STILL OWED: the version 5 proof (`SET_SCHEDULE_APPEARANCE`, signed 2026-11-02, P1102 MEP, Revit 2020) ran one heading only: `units` was 'not given - leave'.** |
| **KK2** | *Back to project settings, and mm with no symbol.* By hand after the kept run: `units=project`, then `units=mm, no symbol` | Use project settings ticked again; then millimetres with no symbol and the rounding kept. **Negative:** `units=kilograms` refused naming every unit Revit offers for a length, the format unchanged. **On Revit 2020 and on 2021 or later both** - the two units routes**D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - STILL OWED: the version 5 proof (`SET_SCHEDULE_APPEARANCE`, signed 2026-11-02, P1102 MEP, Revit 2020) ran one heading only: no units call ran, on any release.** |
| **KK3** | *Column style.* The appearance job's cell-style leg | Positive: *style bold, colour 255 0 0, size ...*; kept by hand, the Length column bold and red, and **Heron KF Duct Schedule 2 (same body text type) NOT bold**. The Font dialog's size settles **the TextSize-unit assumption**. **Negative:** `cellStyle=glowing` refused naming the style words, nothing written. Then `cellStyle=reset`: every override off**D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - STILL OWED: the version 5 proof (`SET_SCHEDULE_APPEARANCE`, signed 2026-11-02, P1102 MEP, Revit 2020) ran one heading only: `cellStyle` was 'not given - leave'.** |
| **KK4** | *Multiple values text, Revit 2022 or later.* The appearance job's third leg on a 2022+ copy | Positive: *multiple values custom '-'* and a row with two system types printing *-*. **Negative:** `sometimes` refused. On Revit 2020 the positive is refused *arrived at Revit 2022*, which is that release's correct answer**D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - STILL OWED: the version 5 proof (`SET_SCHEDULE_APPEARANCE`, signed 2026-11-02, P1102 MEP, Revit 2020) ran one heading only: `multipleValues` was 'not given - leave', and it ran on 2020 only.** |
| **KK5** | *One bad input keeps the good one.* `units=metres` with `cellStyle=glowing` on Length | Units set and read back, style refused once. **Negative:** on 2020, `multipleValues=varies` with `alignment=centre`: multiple values refused, alignment applied**D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - STILL OWED: the version 5 proof (`SET_SCHEDULE_APPEARANCE`, signed 2026-11-02, P1102 MEP, Revit 2020) ran one heading only: neither units nor cell style ran.** |
| **KK6** | *Second route.* A person reads the Formatting tab (Field Format, multiple values) and Modify Schedule - Font for the column after the kept runs | Every value the card reported matches the dialog. **A disagreement is a FRAGMENT-ISSUES row****D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - STILL OWED: the card's proof says `second_route: NOT ESTABLISHED`.** |
| **KK7** | *Calculation.* The sorting job's calculation leg, now `set-schedule-appearance`: HERON KF Ducts, fieldName Length calculating totals; `calculation=minimum and maximum` | Positive: `totalled` 1; `replacedCalculation` says it was calculating totals; the Formatting tab reads *Calculate minimum and maximum*. **Negative:** `calculation=maximum` on Family and Type: `cannotTotal` names it (CanDisplayMinMax), `totalled` 0, the column unchanged**D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - STILL OWED: the version 5 proof (`SET_SCHEDULE_APPEARANCE`, signed 2026-11-02, P1102 MEP, Revit 2020) ran one heading only: `calculation` was 'not given - leave'.** |
| **KK8** | *No calculation, and a word that is not one.* `SET_SCHEDULE_APPEARANCE` by hand, rolled back: `calculation=none` on Length, then `calculation=average` with `alignment=centre` | none: `totalled` 1, *now has no calculation*, the footers show no sum. **Negative:** average refused once, naming the five calculations; no column's calculation touched, the alignment still applied**D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - STILL OWED: the version 5 proof (`SET_SCHEDULE_APPEARANCE`, signed 2026-11-02, P1102 MEP, Revit 2020) ran one heading only: no calculation call ran.** |
| **KK9** | *Calculation left out.* `SET_SCHEDULE_APPEARANCE` with main's `calculateTotals` on, Length only, on a Length set to No calculation | Exactly main's version 4: totals, `totalled` 1, and where it prints. **Negative:** `calculateTotals` on with `calculation=minimum` refused once, the calculation unchanged**D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - STILL OWED: the version 5 proof (`SET_SCHEDULE_APPEARANCE`, signed 2026-11-02, P1102 MEP, Revit 2020) ran one heading only: `calculateTotals` ran false.** |
| **KK10** | *Sorting/Grouping, all at once.* The sorting job's `set-schedule-sort-group` leg: Level then Size; levelOptions *descending, header, footer, no footer title, footer count, blank line;*; grandTotalTitle Total Length; showGrandTotalCount no | Positive: `sorted` 1; `replacedRules` names the Mark sort; `appliedOrder` per level and *grand total ON - title on 'Total Length', count off*; on screen Level descending, grouped, footer with count and no title, blank line. **Record Size's footer title, footer count and blank line as read back: they are Revit's defaults for a new sort level.** **Also settles whether the `;` in `levelOptions` reaches the fragment intact.** **Negative:** levelOptions *descending; bold* refused naming 'bold'; `sorted` 0; `replacedRules` empty; the Mark sort still there**D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - STILL OWED: `SET_SCHEDULE_SORT_GROUP` is PROVEN at version 2 (signed 2026-11-02, P1102 MEP, Revit 2020), but its recorded run sorted one field with every new input 'not given - leave': `levelOptions` and `grandTotalTitle` never ran.** |
| **KK11** | *Flat footer switches.* By hand: Level, Mark with showFooter true, showFooterCount yes, showFooterTitle no, showBlankLine yes | Every level reads *footer on (title off, count on), blank line on*, matching the screen. **Negative:** showFooter false with showFooterCount yes refused, the sort unchanged**D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - STILL OWED: `SET_SCHEDULE_SORT_GROUP` is PROVEN at version 2 (signed 2026-11-02, P1102 MEP, Revit 2020), but its recorded run sorted one field with every new input 'not given - leave': no footer count, title or blank-line switch was sent, so the pair of switches and its refusal never ran.** |
| **KK12** | *Refusals before any change.* By hand: three levelOptions entries for two fields; grandTotalTitle Total with showGrandTotal false | Each refused with *NOTHING WAS SORTED*, the schedule's sort and grand total unchanged**D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - STILL OWED: `SET_SCHEDULE_SORT_GROUP` is PROVEN at version 2 (signed 2026-11-02, P1102 MEP, Revit 2020), but its recorded run sorted one field with every new input 'not given - leave': no `levelOptions` or `grandTotalTitle` refusal ran.** |
| **KK13** | *Every new input left out.* By hand: a version 1 call | Version 1 behaviour: blank line not set; grand total title and count forced on; Revit's defaults recorded**D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - STILL OWED: half answered, not struck. The proof's positive IS a version 1 shaped call - every new input 'not given - leave' - and it ran, the per-level lists coming back (null). But what Revit's defaults are, and the grand total title and count being forced on, were not read back: the proof's lines are cut at 60 characters and record neither.** |
| **KK14** | *Second route.* HERON KF Ducts' Properties after each kept run: Sorting/Grouping per level (ascending/descending, Header, Footer and its title/count/totals choice, Blank line; Grand totals and its custom title) and Length's calculation on Formatting | The same as `appliedOrder` and `SET_SCHEDULE_APPEARANCE`'s read back. **A disagreement is a FRAGMENT-ISSUES row****D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - STILL OWED: the card's proof says `second_route: NOT ESTABLISHED`.** |
| ~~**KK15**~~ | *A column at a place.* The fields job's `add-schedule-fields` leg - version 3: `position` with plain `fieldNames` and no `columnName` | Positive: `added` 1, `appliedOrder` *1 Family and Type, 2 Comments (new), 3 Size, 4 Length*, the Fields tab showing Comments 2nd. **Negative:** position *after ZZZ NO SUCH COLUMN* gives `notPlaced` naming it, `added` 0, Comments **not** added at the end**PASSED - matched 2026-12-03 (D3, a cloud session, no Revit) to the `ADD_SCHEDULE_FIELDS` version 3 proof; nothing was run again.** Signed by Ajmal PS 2026-11-02, P1102 MEP (21,446 elements), Revit 2020, session 59096, rolled back, fingerprint current. Positive: fieldNames Comments with `position` 2 and no columnName - `added 2` (one per schedule), `appliedOrder` *1 Level, 2 Comments (new), 3 ...* on both, so the column sits second, not last. Negative, this row's own: position *after ZZZ NO SUCH COLUMN* - `notPlaced` naming it on both schedules, `added 0`, `appliedOrder` empty, so Comments was NOT added at the end. The Fields tab by eye is KK22's, which stays owed. |
| **KK16** | *Several columns, after a column, and the hidden-field count.* By hand: fieldNames *Mark, Comments*, position *after Size*; then hide Size and run position *3* | Mark then Comments right after Size. With Size hidden, place 3 counts it, as the Fields tab does. **Negative:** position *9* on 3 fields refused *give 1 to 4*, nothing added. Left out (`keep`), the column goes at the end, as before (version 1)**D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - STILL OWED: `ADD_SCHEDULE_FIELDS` is PROVEN at version 3 (signed 2026-11-02, P1102 MEP, Revit 2020), but its run added one column at one position number: a list of columns, 'after Size', the hidden-field count and the out-of-range refusal never ran.** |
| ~~**KK17**~~ | *Reorder.* The fields job's `set-schedule-field-order` leg | Positive: `reordered` 1, *1 Length, 2 Family and Type, 3 Size*, the same on screen. **Negative:** *move ZZZ NO SUCH COLUMN to the front* gives `notPresent`, the Fields tab unchanged**PASSED - matched 2026-12-03 (D3, a cloud session, no Revit) to the `SET_SCHEDULE_FIELD_ORDER` version 1 proof; nothing was run again.** Signed by Ajmal PS 2026-11-02, P1102 MEP (21,446 elements), Revit 2020, session 59096, rolled back, fingerprint current. Positive: *move Room: Name to the front* - `reordered 1`, `appliedOrder` *1 Room: Name, 2 Level, 3 Room: Number ...* (the second schedule has no such column and is named in `notPresent`, nothing written there). Negative, this row's own: *move ZZZ NO SUCH COLUMN to the front* - `notPresent` on both schedules, `reordered 0`, `appliedOrder` empty. The Fields tab by eye is KK22's, which stays owed. |
| **KK18** | *A partial order, a repeat run, an ambiguous name.* By hand: *Comments, Size*; run again; rename Comments' heading to *Size* and run *move Size to the end* | Named columns first, the others after in their own order. Second run `alreadyInOrder` 1, nothing written. **Negative:** two columns answer to 'Size', nothing moved; *Mark, Mark* refused as named twice**D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - STILL OWED: `SET_SCHEDULE_FIELD_ORDER` is PROVEN at version 1 (signed 2026-11-02, P1102 MEP, Revit 2020), but its run was one move to the front: a partial order, a repeat run (`alreadyInOrder` was 0) and an ambiguous name never ran.** |
| **KK19** | *Split refused on 2020.* The fields job's `place-view-on-sheet` leg (version 5), the schedule named in `views`, Revit 2020 | Positive (both left out): placed 1 on KK02 at about 100 / 200 mm, version 4 unchanged. **Negative:** splitInto 2, segment all: the refusal *Split arrived at Revit 2022* in `notDone`, `placed` empty, KK02 empty**D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - STILL OWED: `PLACE_VIEW_ON_SHEET` is PROVEN at version 5 (signed 2026-11-02, Snowdon Towers Sample Architectural, Revit 2024), but its recorded run placed one view and asked no split (`splitAsked false`), on Revit 2024. Its positive (split left out) matches in shape - placed 1 at 200 mm, 150 mm - but this row asks for Revit 2020 and for the split refusal, neither of which ran.** |
| **KK20** | *Split and place, Revit 2022 or later.* `PLACE_VIEW_ON_SHEET`, the schedule in `views`, a 2022+ copy: splitInto *2*, segment *all*, on KK02 | Two instances, segment 1 and segment 2, side by side, not overlapping; Properties shows the schedule split. **Settles what Split(int)'s number means and the bounding-box spacing.** **Negative:** segment *5* refused *has 2 segments*; splitInto *2* on the now split schedule refused *already split***D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - STILL OWED: `PLACE_VIEW_ON_SHEET` is PROVEN at version 5 (signed 2026-11-02, Snowdon Towers Sample Architectural, Revit 2024), but its recorded run placed one view and asked no split (`splitAsked false`): the split of a schedule never ran.** |
| **KK21** | *Split by heights, one segment, and version 4's call on a split schedule. Revit 2022 or later.* `PLACE_VIEW_ON_SHEET`: splitInto *100, 60*, segment *1*; then segment left out | Top segment about 100 mm tall - **settles the unit and meaning of the heights**. Segment left out: record which segment version 4's four-argument Create shows. Also refused whole: splitInto *2* with `oldViewId` (a swap). **Negative:** splitInto *3* with segment *4* refused before any split, nothing split**D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - STILL OWED: `PLACE_VIEW_ON_SHEET` is PROVEN at version 5 (signed 2026-11-02, Snowdon Towers Sample Architectural, Revit 2024), but its recorded run placed one view and asked no split (`splitAsked false`): splitting by heights, one segment and the refusals never ran.** |
| **KK22** | *Second route.* The schedule's Fields tab and the sheet, read by a person after KK15-KK21 | The Fields tab order and the segments on the sheet match every `appliedOrder` and `placedAt`. **A disagreement is a FRAGMENT-ISSUES row****D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - STILL OWED: the cards' proofs say `second_route: NOT ESTABLISHED`.** |
| **KK23** | *Schedule switches.* The options job's `set-schedule-options` leg | Positive: `changed` 3, `applied` *Show Title yes -> no, Show Headers yes -> no, Grid lines on sheets yes -> no*, HERON KF Other Schedule untouched. **Negative:** `showTitle maybe` refused naming the word; `changed` 0**D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - STILL OWED: half answered, not struck. `SET_SCHEDULE_OPTIONS` is PROVEN at version 1 (signed 2026-11-02, P1102 MEP, Revit 2020), but its recorded run flipped Show Title and Show Headers only (`changed 4`, two schedules), and its negative matches this row's - `showTitle=maybe` refused *Show Title takes yes or no, not 'maybe'*, `changed 0`. Grid lines on sheets ('not given - leave') never ran, so `changed 3` and the third applied item are unanswered.** |
| **KK24** | *Text types.* `headerTextType` and `bodyTextType` set to two other text types in the project, kept | `applied` reading *'<old>' -> '<new>'*, the sheet showing them, another schedule on the old type unchanged. **Negative:** `ZZZ No Such Text` refused listing the text types**D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - STILL OWED: `SET_SCHEDULE_OPTIONS` is PROVEN at version 1 (signed 2026-11-02, P1102 MEP, Revit 2020), but its recorded run flipped Show Title and Show Headers only: the text types were 'not given - leave'.** |
| **KK25** | *Striped rows, Revit 2021 or later.* `stripedRows yes`, `stripedRowsOnSheets yes`, `stripedRowColour #DCEBFA` | Both read back. **Settles which StripedRowPattern the Appearance tab's swatch is** (the card assumes SecondRow). **Negative:** on Revit 2020 both named in `notApplicable`, `stripedRows` still set**D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - STILL OWED: `SET_SCHEDULE_OPTIONS` is PROVEN at version 1 (signed 2026-11-02, P1102 MEP, Revit 2020), but its recorded run flipped Show Title and Show Headers only: striped rows never ran.** |
| **KK26** | *Row height, Revit 2024 or later.* `rowHeightMm 8` | Reads back *8 mm* with the override shown, the rows taller. **Settles whether RowHeightOverride must be All.** **Negative:** on 2020 to 2023 named in `notApplicable`, nothing else lost**D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - STILL OWED: `SET_SCHEDULE_OPTIONS` is PROVEN at version 1 (signed 2026-11-02, P1102 MEP, Revit 2020), but its recorded run flipped Show Title and Show Headers only: row height never ran.** |
| **KK27** | *Links, filter by sheet, embedded.* `includeLinks yes` with a link loaded; on 2023 or later `filterBySheet yes` on a door schedule on a sheet; on a space schedule `embeddedSchedule Mechanical Equipment`, then `none` | Each *before -> after*, seen in the Fields and Filter tabs. **Negative:** `embeddedSchedule` on a duct schedule refused (CanHaveEmbeddedSchedule), nothing changed**D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - STILL OWED: `SET_SCHEDULE_OPTIONS` is PROVEN at version 1 (signed 2026-11-02, P1102 MEP, Revit 2020), but its recorded run flipped Show Title and Show Headers only: links, filter by sheet and embedded schedule never ran.** |
| ~~**KK28**~~ | *Group headers.* The options job's `group-schedule-headers` leg | Positive: `grouped` 1, *Size* above Width and Height, the body row and columns used recorded. **If refused naming the rows tried, the row-number assumption is wrong: record the rows, do not sign.** **Negative:** `ZZZ No Such Column` gives `notPresent`, `grouped` 0**PASSED - matched 2026-12-03 (D3, a cloud session, no Revit) to the `GROUP_SCHEDULE_HEADERS` version 1 proof; nothing was run again.** Signed by Ajmal PS 2026-11-02, P1102 MEP (21,446 elements), Revit 2020, session 59096, rolled back, fingerprint current. Positive: caption Room over Room: Number to Room: Name - *grouped under 'Room' (asked at body row 0, columns 1 to 2); read back: row 0 reads 'Room'*, `grouped 1`: not refused, so the row-number assumption held and the row and columns used are recorded. Negative, this row's own: fromColumn *ZZZ No Such Column* - `notPresent`, `grouped 0`. The view by eye is KK30's, which stays owed. |
| **KK29** | *Ungroup.* `mode ungroup`, `caption Size` after KK28 kept | The caption gone in the view and in the read back. **Negative:** on a schedule with no group, refused *no group heading*, nothing changed**D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - STILL OWED: `GROUP_SCHEDULE_HEADERS` is PROVEN at version 1 (signed 2026-11-02, P1102 MEP, Revit 2020), but `mode` was 'not given - group': ungroup never ran.** |
| **KK30** | *Second route.* Schedule Properties (Appearance, Fields, Filter tabs) and the schedule view, read by a person after KK23-KK29 | Every setting the cards reported matches the dialog. **A disagreement is a FRAGMENT-ISSUES row****D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - STILL OWED: the cards' proofs say `second_route: NOT ESTABLISHED`.** |
| **KK31** | *A material takeoff.* The kinds job's `create-schedule` leg | Positive: `created` filled; `madeAs` *a material takeoff of 'Walls' with 2 column(s)*; `missingFields` empty; HERON KF Takeoff under Schedules/Quantities. **Negative:** `listKind` *revision schedule* with Ducts refused, naming Revisions; `created` empty; no new view**D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - STILL OWED: `CREATE_SCHEDULE` is PROVEN at version 4 (signed 2026-11-16, Heron OC Tags, Revit 2024), but its recorded run made one keynote legend only: a material takeoff and the revision-schedule refusal never ran.** |
| **KK32** | *Revision schedule, by hand.* `listKind=revision schedule`, `categoryId=Revisions` and again with no category, rolled back | A Revision Schedule view both times; `madeAs` naming Revisions. **Negative:** `listKind=revision schedule`, `categoryId=Walls` refused, nothing made**D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - STILL OWED: `CREATE_SCHEDULE` is PROVEN at version 4 (signed 2026-11-16, Heron OC Tags, Revit 2024), but its recorded run made one keynote legend only: a revision schedule never ran.** |
| **KK33** | *Keynote legend, by hand.* `listKind=keynote legend`, `categoryId=Keynote Tags` and again with no category | A keynote legend under Legends; `madeAs` naming Keynote Tags. **Negative:** `categoryId=Ducts` refused naming Keynote Tags, nothing made**D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - STILL OWED: half answered, not struck. `CREATE_SCHEDULE` is PROVEN at version 4 (signed 2026-11-16, Heron OC Tags, Revit 2024), but its recorded run made one keynote legend only - with no category, read back as a schedule of 'Keynote Tags' with 2 columns - and its negative has this row's shape (categoryId Walls, not Ducts: *a keynote legend lists Keynote Tags ... NOTHING WAS CREATED*). The run with `categoryId=Keynote Tags` given never ran.** |
| **KK34** | *Note block, by hand.* `listKind=note block`, `categoryId=Generic Annotations` (or no category), `noteBlockFamily=` a loaded Generic Annotation family | A Note Block of that family; record whether `madeAs` prints the family - **settles whether the definition's family id is the family**. **Negative:** `noteBlockFamily` left out refused, listing the families a note block can list; nothing made**D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - STILL OWED: `CREATE_SCHEDULE` is PROVEN at version 4 (signed 2026-11-16, Heron OC Tags, Revit 2024), but its recorded run made one keynote legend only: a note block never ran.** |
| **KK35** | *Area schedule of one scheme, by hand.* `categoryId=Areas`, `areaScheme=Gross Building` | An area schedule; `madeAs` naming the scheme. **Negative:** `areaScheme=ZZZ NO SUCH SCHEME` refused listing the schemes; `areaScheme=Gross Building` with Ducts refused; nothing made**D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - STILL OWED: `CREATE_SCHEDULE` is PROVEN at version 4 (signed 2026-11-16, Heron OC Tags, Revit 2024), but its recorded run made one keynote legend only: an area schedule never ran.** |
| **KK36** | *Keys in a key schedule.* The kinds job's `add-key-schedule-rows` leg, on HERON KF Room Key (empty) | Positive: `added` 2; `addedKeys` naming both; after a kept run by hand, a room's key drop-down offers them. The key schedule made by `CREATE_SCHEDULE` with `listKind=key`. **Settles whether inserting a row in a key schedule's body makes a key, on each release run.** A rolled-back *Revit added no key* is a finding for row 5b-1367, not a failed arrangement. Then *Finish A, Finish C*: `added` 1, A listed as already there. **Negative:** HERON KF Duct Schedule refused as not a key schedule; `added` 0**D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - STILL OWED: half answered, not struck. `ADD_KEY_SCHEDULE_ROWS` is PROVEN at version 1 (signed 2026-11-16, rig 3,341 elements, Revit 2024, session 8292, rolled back): `added 2`, `addedKeys` *RIG Finish A* (row 2) and *RIG Finish B* (row 3), and its negative - an element schedule refused *NO KEY WAS ADDED ... not a key schedule*, `added 0` - both match this row. Not run: Finish A with Finish C (`alreadyThere` was 0), the kept run and the room's drop-down, a key schedule made by `CREATE_SCHEDULE`, and the row's 'each release run' (2024 only).** |
| **KK37** | *Second route.* View - Schedules - Material Takeoff, Note Block, Keynote Legend, Schedule/Quantities with Areas and a scheme; Modify Schedule - Insert Data Row on the key schedule, read by a person | Each view the same kind, category and columns as Heron's; the key rows typed by hand behave as Heron's do. **A disagreement is a FRAGMENT-ISSUES row****D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - STILL OWED: the cards' proofs say `second_route: NOT ESTABLISHED`.** |
| **KK38** | *Probe, not a proof: a Percentage field (item 18).* On any scratch schedule, in a rolled-back run: `AddField(ScheduleFieldType.Percentage)` then `PercentageOf` set to a number column | Record whether Revit takes it. **Yes** means a percentage column can be built and is a new card for the owner to ask for; **no** records it beside Calculated Value as a Revit limit in row 5b-1367. Nothing is built either way until this has run**D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - STILL OWED: a probe, never run.** |
| **KK39** | *Item 21, read by hand.* On one scratch schedule: `DUPLICATE_VIEW` with each option, `APPLY_VIEW_TEMPLATE` with a schedule template and with a plan template, `SET_VIEW_PHASE` with the schedule chained from `FIND_SCHEDULES`, `RENAME_ELEMENTS` on the schedule clicked on a sheet - each rolled back | What each did, against [the investigation's table](../work-notes/investigations/2026-11-01-schedule-settings.md) section 2. **And whether Schedule Properties shows a Phase Filter** - `SET_VIEW_PHASE`'s comment says a schedule has none. A disagreement is a FRAGMENT-ISSUES row**D3 2026-12-03 (a cloud session, no Revit; nothing was run again) - RE-RUN ON THE MERGED CARD: four of the five calls are retired cards: `DUPLICATE_VIEW` (into `DUPLICATE_VIEWS`), `SET_VIEW_PHASE` (into `SET_VIEW_PROPERTIES`), `RENAME_ELEMENTS` (into `EDIT_TEXT_VALUES`) and `FIND_SCHEDULES` (into `FIND_VIEWS`), all merged 2026-11-01 and DEPRECATED, so the row cannot be run as written; only `APPLY_VIEW_TEMPLATE` is itself. If the case is still wanted it runs on the four successors, and the Phase Filter question is unchanged. Nothing recorded answers it.** |

**Written back 2026-11-12, read in a cloud container (no Revit) - nothing was run here.** Since this group was
written: `SET_SCHEDULE_APPEARANCE` reads PROVEN on its card, at version 5 - its `proof` block is signed by Ajmal PS,
2026-11-02, on P1102 MEP (21,446 elements), Revit 2020, session 59096. `SET_SCHEDULE_SORT_GROUP` reads PROVEN on its
card, at version 2 - its `proof` block is signed by Ajmal PS, 2026-11-02, on P1102 MEP (21,446 elements), Revit 2020,
session 59096. `ADD_SCHEDULE_FIELDS` reads PROVEN on its card, at version 3 - its `proof` block is signed by Ajmal PS,
2026-11-02, on P1102 MEP (21,446 elements), Revit 2020, session 59096. `SET_SCHEDULE_FIELD_ORDER` reads PROVEN on its
card, at version 1 - its `proof` block is signed by Ajmal PS, 2026-11-02, on P1102 MEP (21,446 elements), Revit 2020,
session 59096. `SET_SCHEDULE_OPTIONS` reads PROVEN on its card, at version 1 - its `proof` block is signed by Ajmal
PS, 2026-11-02, on P1102 MEP (21,446 elements), Revit 2020, session 59096. `GROUP_SCHEDULE_HEADERS` reads PROVEN on
its card, at version 1 - its `proof` block is signed by Ajmal PS, 2026-11-02, on P1102 MEP (21,446 elements), Revit
2020, session 59096. `CREATE_SCHEDULE` reads PROVEN on its card, at version 3 - its `proof` block is signed by Ajmal
PS, 2026-11-02, on P1102 MEP (21,446 elements), Revit 2020, session 33624. `PLACE_VIEW_ON_SHEET` reads PROVEN on its
card, at version 5 - its `proof` block is signed by Ajmal PS, 2026-11-02, on Snowdon Towers Sample Architectural
(34,509 elements), Revit 2024, session 57392. Of the other cards this group names: `ADD_KEY_SCHEDULE_ROWS` reads DRAFT
at version 1. So where this page calls a card named here DRAFT, or says nothing has run in Revit, that was true when
it was written and is out of date as a statement about the card. Whether KK1 to KK39 were what that proof ran is NOT
sorted here: for the owner.

### Ready to run (2026-12-09)

Written 2026-12-09 in a cloud session with no Revit - **nothing here was run, nothing is a result.** Owed on
main: KK1-KK14, KK16, KK18-KK27, KK29-KK39 (KK15, KK17, KK28 are struck). Every card is PROVEN, so `batch-prove`
says ALREADY on the release its proof records, and four of the five 2026-11-01 job files are REFUSED off that
release for a retired setup step. **Job files** cover only a release no proof records: KK19, KK31, KK36 on
Revit 2020; KK25, KK26 on Revit 2024. Everything else is by hand.

**Before you start.** Build each rig as its 2026-11-01 job file's header says (table above), in Revit 2020.
For the *2021*, *2022*, *2023*, *2024 or later* lines, open that rig in Revit 2024 and Save As the same name
with ` 2024` on the end. Ask to Keep **ON** - press **Discard** after reading unless the line says Keep.
Command lines run in Git Bash from the Heron folder, after **Free this model** on the ribbon if the chat used
Heron in the last three minutes. Paste once, then set `M` to the rig's title before each part:

```bash
export HERON_CLIENT_ID=j9-kk
F() { python mcp/client/heron_bridge_client.py fragment --in "$M" "$@" < /dev/null; }
```

`F <card> --write ...` is rolled back - nothing is kept. Click the schedule named first; the binding note must
read *elements from the selection (N)* with the N you clicked. A chat line is typed with the schedule clicked,
or its view open.

**Appearance rig** - `M="Heron Schedules KF Appearance"`, both duct schedules on sheet KK01.

- **KK1** - both schedules clicked: `F set-schedule-appearance --write --set fieldName=Length --set "units=metres,
  2 decimal places, m"`; then `... --set fieldName=Type ...` the same. PASS: on both, *units project settings
  (Millimeters (mm), ...) -> Meters (m), 2 decimal places*; Type refused *not a number with units*, nothing
  applied. Then in the chat *"show the Length column in metres, 2 decimal places, symbol m"* - **Keep** - and
  Formatting > Length > Field Format: Use project settings unticked, Meters, 2 decimal places, m.
- **KK2** - after KK1's Keep, in the chat: *"set Length back to project units"* - Keep; then *"show Length in
  millimetres with no symbol"* - Keep. PASS: Use project settings ticked; then mm, no symbol, rounding kept. Then
  `F set-schedule-appearance --write --set fieldName=Length --set units=kilograms`: refused naming the units a
  length takes, format unchanged. Again on the ` 2024` copy (the 2021-on route).
- **KK3** - click **Heron KF Duct Schedule** only: `F set-schedule-appearance --write --set fieldName=Length --set
  "cellStyle=bold, colour red, size 3 mm"`, then `--set cellStyle=glowing`. PASS: *style bold, colour 255 0 0,
  size ...*; glowing refused naming the style words. Then the bold-red one in the chat - **Keep** - Length bold
  and red, Heron KF Duct Schedule 2 NOT bold; write down the Font dialog's size (the TextSize-unit question).
  Then *"reset the Length column's style"* - Keep - every override off.
- **KK4** - on the ` 2024` copy: `F set-schedule-appearance --write --set "fieldName=System Type" --set
  "multipleValues=custom: -"`, then `--set multipleValues=sometimes`. PASS: *multiple values custom '-'*;
  sometimes refused. The positive on the 2020 rig: refused *arrived at Revit 2022*. To see a row print *-*,
  run the positive through the chat and Keep.
- **KK5** - `F set-schedule-appearance --write --set fieldName=Length --set units=metres --set cellStyle=glowing`.
  PASS: units set and read back, style refused once. Then on 2020 `--set fieldName=Length --set
  multipleValues=varies --set alignment=centre` (the row names no column; Length is used): multiple values
  refused, alignment applied.
- **KK6** - after the kept runs: Formatting tab (Field Format, multiple values) and Modify Schedule > Font for
  Length. PASS: every value as the answers said. FAIL: any difference - a FRAGMENT-ISSUES row.

**Sorting rig** - `M="Heron Schedules KF Sorting"`, schedule HERON KF Ducts (not on a sheet - open its view).

- **KK7** - in the chat: *"on HERON KF Ducts, make Length calculate minimum and maximum"* - Keep. PASS: `totalled`
  1, `replacedCalculation` says it was calculating totals, Formatting reads Calculate minimum and maximum.
  Ctrl+Z. Then *"make Family and Type calculate its maximum"*: `cannotTotal` names it, `totalled` 0.
- **KK8** - *"set Length to no calculation"* - Keep: `totalled` 1, *now has no calculation*, no sum in the
  footers; Ctrl+Z. Then *"set Length's calculation to average and centre it"*: average refused once naming the
  five calculations, alignment applied.
- **KK9** - set Length to No calculation by hand; *"turn on Calculate totals for Length"*: totals, `totalled` 1,
  where it prints. Then *"turn on totals for Length and set its calculation to minimum"*: refused once,
  calculation unchanged.
- **KK10** - both legs, rolled back: `python mcp/client/heron_bridge_client.py validate --in "$M" --out
  "$TEMP/heron-work/j9/kk10.json" --write --setup find-views --keep-chain --set viewType=Schedule --set
  "nameContains=HERON KF Ducts" --set "sortFieldNames=Level, Size" --set descending=false --set showHeader=false
  --set showFooter=false --set showGrandTotal=true --set itemized=true --set "levelOptions=descending, header,
  footer, no footer title, footer count, blank line;" --set "grandTotalTitle=Total Length" --set
  showGrandTotalCount=no --negative-set viewType=Schedule --negative-set "nameContains=HERON KF Ducts"
  --negative-set "sortFieldNames=Level, Size" --negative-set "levelOptions=descending; bold"
  set-schedule-sort-group` (`mkdir -p "$TEMP/heron-work/j9"` first). PASS: `sorted` 1, `replacedRules` names
  the Mark sort, *grand total ON - title on 'Total Length', count off*, and the `;` arrived whole; write down
  Size's footer title, count and blank line. Negative: refused naming 'bold', `sorted` 0, Mark sort kept.
- **KK11** - *"sort HERON KF Ducts by Level then Mark, footer on with count and no title, blank line on"*:
  every level *footer on (title off, count on), blank line on*. Then *"footer off but footer count on"*:
  refused, sort unchanged.
- **KK12** - *"sort by Level and Size with level options: descending; header; footer"* (three for two fields),
  then *"grand total title Total, grand totals off"*: each refused *NOTHING WAS SORTED*, nothing changed.
- **KK13** - *"sort HERON KF Ducts by Level"* (no other setting) - Keep - and open Sorting/Grouping. PASS:
  blank line not set, grand total title and count switched on; write down Revit's defaults as shown. Ctrl+Z.
- **KK14** - after each kept run: Sorting/Grouping per level and Length's Formatting. PASS: as the answers
  said. FAIL: any difference - a FRAGMENT-ISSUES row.

**Fields rig** - `M="Heron Schedules KF Fields"`, Heron KF Duct Schedule on KK01, KK02 empty.

- **KK16** - schedule clicked on KK01: *"add Mark and Comments to this schedule after Size"*: Mark then Comments
  right after Size. Discard. Hide Size by hand, then *"add Comments at position 3"*: counted with Size hidden,
  as the Fields tab counts. *"add Comments at position 9"*: refused *give 1 to 4*, nothing added. *"add
  Comments"* with no place: at the end.
- **KK18** - add Comments by hand first. *"order the columns Comments, Size"* - Keep: those two first, the rest
  after in their own order; the same again: `alreadyInOrder` 1, nothing written. Head Comments *Size* by hand,
  then *"move Size to the end"*: two columns answer to Size, nothing moved; *"order Mark, Mark"*: refused as
  named twice.
- **KK19** - Revit 2020, a job file reused: `python tools/batch-prove.py
  tools/jobs/schedule-settings-fields-scratch-2026-11-01.yaml --release 2020 --only place-view-on-sheet
  --session <pid>`. PASS: placed 1 on KK02 at about 100 / 200 mm; negative `notDone` *Split arrived at Revit
  2022*, `placed` empty, KK02 empty.
- **KK20** - the ` 2024` copy: `F place-view-on-sheet --write --set sheetId=KK02 --set "views=Heron KF Duct
  Schedule" --set at=100,200,0 --set splitInto=2 --set segment=all`. PASS: two instances, segments 1 and 2,
  side by side; write down the spacing. Then `--set segment=5`: refused *has 2 segments*. Then the first line
  through the chat - **Keep** - and the same split again: refused *already split*.
- **KK21** - the ` 2024` copy: `F place-view-on-sheet --write --set sheetId=KK02 --set "views=Heron KF Duct
  Schedule" --set at=100,200,0 --set "splitInto=100, 60" --set segment=1`: the top segment about 100 mm tall
  (the unit of the heights). The same with `--set segment=none`: write down which segment shows. `--set
  splitInto=2 --set oldViewId=<id of a view already on KK02>`: refused whole. `--set splitInto=3 --set segment=4`: refused
  before any split.
- **KK22** - after KK16-KK21: the Fields tab and the sheet. PASS: as every `appliedOrder` and `placedAt` said.

**Options rig** - `M="Heron Schedules KF Options"`, HERON KF Duct Schedule on HERON KF Sheet.

- **KK23** - schedule clicked: `F set-schedule-options --write --set showTitle=no --set showHeaders=no --set
  gridLinesOnSheets=no`, then `--set showTitle=maybe`. PASS: `changed` 3, the three *yes -> no* lines,
  HERON KF Other Schedule untouched; maybe refused, `changed` 0.
- **KK24** - `F set-schedule-options --write --set "headerTextType=<a text type>" --set "bodyTextType=<another>"`
  - OWNER: two text types the rig has (Annotate > Text, type list); none is recorded. PASS: each *'<old>' ->
  '<new>'*; through the chat with Keep the sheet shows them and another schedule keeps the old type. `--set
  "headerTextType=ZZZ No Such Text"`: refused listing the text types.
- **KK25** - Revit 2024, a job file: `python tools/batch-prove.py
  tools/jobs/j9-kk-options-stripes-revit2024-2026-12-09.yaml --release 2024 --session <pid>` (also KK26). Then
  the same values through the chat - **Keep** - and the Appearance tab: write down which row the swatch is. On
  the 2020 rig `F set-schedule-options --write --set stripedRows=yes --set stripedRowsOnSheets=yes --set
  "stripedRowColour=#DCEBFA"`: the two named in `notApplicable`, `stripedRows` still set.
- **KK26** - in KK25's job. Through the chat on the ` 2024` copy with Keep: rows taller, write down whether the
  override shows All. On the 2020 rig `--set rowHeightMm=8`: named in `notApplicable`, nothing else lost.
- **KK27** - needs more rig, by hand: link *Heron Schedules KF Kinds.rvt* (it has ducts) into the options rig,
  then `--set includeLinks=yes`: *no -> yes*, the linked ducts listed. On the ` 2024` copy: two doors in a wall,
  a Door Schedule on a sheet with the plan, `--set filterBySheet=yes` on it: only the sheet's doors. Spaces and
  a Space Schedule, `--set "embeddedSchedule=Mechanical Equipment"` then `none`. Negative: `embeddedSchedule`
  on the duct schedule refused, nothing changed.
- **KK29** - in the chat, schedule clicked: *"group the Width and Height headings under Size"* - Keep; then
  *"ungroup the Size heading"* - Keep: the caption gone in the view and the answer. On HERON KF Other Schedule
  (no group): refused *no group heading*, nothing changed.
- **KK30** - after KK23-KK29: Appearance, Fields and Filter tabs and the view. PASS: as the answers said.

**Kinds rig** - `M="Heron Schedules KF Kinds"`. Nothing to click: these cards take names.

- **KK31** - Revit 2020, a job file reused: `python tools/batch-prove.py
  tools/jobs/schedule-settings-kinds-scratch-2026-11-01.yaml --release 2020 --only create-schedule --session
  <pid>`. PASS: `madeAs` *a material takeoff of 'Walls' with 2 column(s)*, `missingFields` empty; negative
  refused naming Revisions, `created` empty.
- **KK32** - `F create-schedule --write --set "listKind=revision schedule" --set categoryId=Revisions --set
  "scheduleName=HERON KF Revisions"`, again without `categoryId`, then with `--set categoryId=Walls`. PASS: a
  Revision Schedule both times, `madeAs` naming Revisions; Walls refused, nothing made.
- **KK33** - `F create-schedule --write --set "listKind=keynote legend" --set "categoryId=Keynote Tags" --set
  "scheduleName=HERON KF Keynotes"`, then `--set categoryId=Ducts`. PASS: a keynote legend naming Keynote
  Tags; Ducts refused naming Keynote Tags.
- **KK34** - `F create-schedule --write --set "listKind=note block" --set "categoryId=Generic Annotations" --set
  "noteBlockFamily=<family>" --set "scheduleName=HERON KF Notes"` - OWNER: a Generic Annotation family loaded
  in the rig; none is recorded. Then without `noteBlockFamily`. PASS: a Note Block of that family - write down
  whether `madeAs` prints the family; without it refused listing the families. Nothing made.
- **KK35** - `F create-schedule --write --set categoryId=Areas --set "areaScheme=Gross Building" --set
  "scheduleName=HERON KF Areas"`, then `--set "areaScheme=ZZZ NO SUCH SCHEME"`, then Gross Building with `--set
  categoryId=Ducts`. PASS: an area schedule naming the scheme; the other two refused, nothing made.
- **KK36** - Revit 2020, a job file: `python tools/batch-prove.py
  tools/jobs/j9-kk-key-rows-revit2020-2026-12-09.yaml --release 2020 --session <pid>`. Then by hand: *"add key
  HERON KF Finish A to HERON KF Room Key"* - Keep; *"add keys HERON KF Finish A and HERON KF Finish C"*: `added` 1, A already
  there; a room's key drop-down offers them. A key schedule made by *"create a room key schedule"*, then keys
  added to it.
- **KK37** - make each kind by hand (View > Schedules) and Insert Data Row on the key schedule. PASS: the same
  kind, category and columns as Heron's. FAIL: a difference - a FRAGMENT-ISSUES row.
- **KK38** - **not ready.** A probe of Revit's API (`AddField` with Percentage) that no Heron card sends; it needs
  a one-off script nobody has written.
- **KK39** - the four retired calls run on their successors, schedule clicked, each Discarded: *"duplicate this
  schedule"* (each option), *"apply the <template> view template"* with a schedule template and a plan
  template, *"set this schedule's phase to New Construction"*, *"rename this schedule to HERON KF Renamed"*.
  Write down what each did against the investigation's section 2, and whether Schedule Properties shows a
  Phase Filter.
