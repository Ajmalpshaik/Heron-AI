# Needs checking — Group OC

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone. **The
> register's rules, and every group's place in it, are on that page.** A new row for this group goes in
> this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads it back
> into the register for every tool that reads it, so a row here is seen exactly as it was seen there.

## Group OC - tags, move and schedules from the villa 2 field reports, repaired in code and not yet run: rows 5b-1707, 5b-1730, 5b-1731, 5b-1732, 5b-1733 and 5b-1736 (2026-11-16)

**Tracked as GitHub issue [#974](https://github.com/Ajmalpshaik/Heron-AI/issues/974) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

Sruthina's field reports on Revit 2024, model `villa 2` - Ajmalpshaik/Heron-AI#853 and #854 - recorded six
defects in the tag, move and schedule cards. On 2026-11-16, on the owner's word *"fix all issues"* and his word
of 2026-11-11 that a fragment found wrong may be changed even though it is proven, each was repaired in code
on the branch `claude/loving-brown-t1boj3`. **Six PROVEN cards are DRAFT again at a new version, each old
proof kept on its card as the record** ([D-30](../DECISIONS.md)):

| Card | Was | Now | Row | Rows here |
|---|---|---|---|---|
| `move-elements` (`MOVE_ELEMENTS`) | PROVEN v2 | DRAFT v3 | [5b-1707](../fragment-issues/row-5b-1707.md), [5b-1733](../fragment-issues/row-5b-1733.md) | OC1, OC2 |
| `report-location` (`REPORT_LOCATION`) | PROVEN v4 | DRAFT v5 | [5b-1733](../fragment-issues/row-5b-1733.md) | OC3 |
| `create-schedule` (`CREATE_SCHEDULE`) | PROVEN v3 | DRAFT v4 | [5b-1730](../fragment-issues/row-5b-1730.md) | OC4 |
| `find-overlapping-tags` (`FIND_OVERLAPPING_TAGS`) | PROVEN v1 | DRAFT v2 | [5b-1731](../fragment-issues/row-5b-1731.md) | OC5 |
| `arrange-tags` (`ARRANGE_TAGS`) | PROVEN v1 | DRAFT v2 | [5b-1732](../fragment-issues/row-5b-1732.md) | OC6 |
| `filter-elements-by-category` (`FILTER_ELEMENTS_BY_CATEGORY`) | PROVEN v6 | DRAFT v7 | [5b-1736](../fragment-issues/row-5b-1736.md) | OC7, OC8 |

Every card compiles on every release it claims, 2020 to 2027 (`tools/check-fragments-compile.py`, in a cloud
container, 2026-11-16). **None of it has run in Revit.** `TAG_ELEMENTS_IN_VIEW` is not changed - OC8 runs it,
PROVEN, on the selection OC7's card now makes.

**`FILTER_ELEMENTS_BY_CATEGORY` is the selector almost every setup chain uses**, and while it is DRAFT a
sentence a modeller types offers it rather than running it (Group NK's note). Every other job here selects
through it, which `batch-prove` allows - a setup step is not the card under proof. **Run OC7 first** and sign
it if it holds, so the card is PROVEN again before the rest.

**The job file:** [`tools/jobs/tags-move-schedules-oc-revit2024-2026-11-16.yaml`](../../tools/jobs/tags-move-schedules-oc-revit2024-2026-11-16.yaml)
- OC1 and OC2 as one job, and OC4 to OC7. OC3, OC8, OC1's and OC6's second halves are by hand: each row says how.

**The model - Heron builds it, on Revit 2024 first, and it is never the owner's own work.** Every run below is
ROLLED BACK; only OC0 is kept - **and OC3's second half, which KEEPS one move, runs LAST of all**, after
every other row, or on the saved file reopened: it moves every tag 1000 mm, and the other rows are arranged on
where OC0 left them. Read what the verdict quotes before signing: the runner cannot read a sentence.

| ID | Do this | Pass looks like |
|---|---|---|
| ~~**OC0**~~ | *Arrange, with Heron's own PROVEN cards, KEPT - Revit 2024.* (1) `CREATE_FAMILY_DOCUMENT` - an ADMIN card: the owner's **Admin** switch on in Settings - `templatePath=English\DefaultMetric.rte`, `savePath=%TEMP%\heron-work\oc\Heron OC Tags.rvt`; `ACTIVATE_DOCUMENT` on it. (2) `CREATE_WALL`, *Generic - 200mm*, Level 1, height 3000: W1 `0,0 → 8000,0`, W2 `8000,0 → 8000,5000`, W3 `8000,5000 → 0,5000`, W4 `0,5000 → 0,0`, W5 `4000,0 → 4000,5000` (two rooms), and W6 `0,9000 → 8000,9000`, standing apart. (3) `PLACE_HOSTED_FAMILY`, the template's single flush door, D1 in W1 at `2000,0`, D2 in W3 at `6000,5000` and D3 in W6 at `4000,9000`. (4) `PLACE_ROOMS` on Level 1 at `2000,2500` and `6000,2500` - Room 1 and Room 2. (5) In `FloorPlan: Level 1` (1:100): `TAG_ELEMENTS_IN_VIEW` on the three doors and on the two rooms, no leader - D2's tag stays where Revit puts it, on W3. (6) `MOVE_ANNOTATION` - D1's tag head onto Room 1's tag head. (7) `DRAW_FAMILY_DETAIL_LINES` in the plan: one detail line `5000,2500 → 7000,2500` through Room 2's tag. (8) `CREATE_LINEAR_DIMENSION` in the plan from W2 to W5 along `4000,4200 → 8000,4200`. (9) `CREATE_TEXT_NOTE` in the plan at `1000,7000`, "OC note". (10) **By hand**, View > Section: a section line drawn across the plan at `y = 2500` from `x = -1000` to `x = 9000`, looking north (towards W3 and W6), far clip beyond W6, named *OC Section* - by hand because `CREATE_SECTION_VIEW` puts its cut at the near face of a box sized round the elements, which on W5 lies past the building (row 5b-1801). Read it with `REPORT_VIEW_SETTINGS` and write down its *"cuts through"* point (`View.Origin`) beside where the line is drawn: that and the plane OC7's finding prints are the two readings row 5b-1801 compares. (11) **By hand**, W6's Location Line set to *Finish Face: Exterior* in Properties (the wall stays put); then `MOVE_ANNOTATION` D3's tag so its box sits 50 mm clear of W6's INTERIOR face - OC5's sign case. Write down its name, W6's id, *Generic - 200mm*'s type id and the four tags' ids (Manage > IDs of Selection); put them in the job file for `0000001`, `0000002`, `0000003` to `0000006` and the section's name. Save with `SAVE_DOCUMENT` | The title bar reads *Heron OC Tags*. The plan shows six walls, three doors, two rooms, five tags - D1's tag ON Room 1's tag, D2's on W3, D3's just clear of W6 - a detail line through Room 2's tag, a dimension, a text note, and a section line across W5. **Every step's answer names what it made; a step that refused is written here with its words, and the row it was arranged for waits.** Where a card could not do a step, the step is done by hand and the row says so - never a guess **STRUCK 2026-12-03 (R2, a cloud session, no Revit) - the arrangement was made and kept in the run of 2026-11-16 (Revit 2024) and every row below ran on it; nothing was run again** |
| ~~**OC1**~~ | *`move-elements` v3, [row 5b-1707](../fragment-issues/row-5b-1707.md) - the NEGATIVE of the one batch job OC1 and OC2 share (a card has one proof). Write, rolled back.* Setup `filter-elements-by-id` kept in the chain: W6's id **and** *Generic - 200mm*'s type id, `offset=1000,0,0`. **By hand, then:** W6's id alone, the same offset, `validate move-elements --write --setup filter-elements-by-id --keep-chain` | Negative `moved 0`, `notModelElements` the type's id, and the finding *"1 of the 2 element(s) handed in are not elements of the model - a type, a family or something with no category (id ...) ... Nothing was moved"*. **W6 must not have moved.** Version 2 moved W6 and put the type in `blocked` or `unverified`. By hand: `moved 1`, W6 in `movedIds`, `notModelElements` empty - typed ids as such are not refused **STRUCK 2026-12-03 (R2, a cloud session, no Revit) - the run of 2026-11-16 in this group (Revit 2024) passed it, positive and negative; the card has since moved to version 6 (DRAFT) - this check held on the version it asked for; nothing was run again** |
| ~~**OC2**~~ | *`move-elements` v3, [row 5b-1733](../fragment-issues/row-5b-1733.md) - the POSITIVE of that job.* The four tags - D1's, D2's, Room 1's and Room 2's - by id, `offset=1000,0,0`. **By hand, then:** D1 and D1's tag together; and the template's elevation marker by id | `moved 4`, `unverified` empty, *"4 moved the whole offset, 0 part of it, 0 did not move, 0 could not be read back"*. Version 2 gave *"0 moved ... 4 could not be read back"*. By hand: the door `moved`; its tag, if Revit carried it as well, in `unverified` with *"moved FURTHER than the offset"* - never in `partly`. The elevation marker moved, **not refused** - if it is refused as having no category, write down what its Category reads: the rule is too wide **STRUCK 2026-12-03 (R2, a cloud session, no Revit) - the run of 2026-11-16 in this group (Revit 2024) passed it, positive and negative; the card has since moved to version 6 (DRAFT) - this check held on the version it asked for; nothing was run again** |
| ~~**OC3**~~ | *`report-location` v5, row 5b-1733. By hand, read only - TRACKING (D-53), because the site makes the answer never empty.* `validate report-location` with the two door tags selected; then the two room tags; then the text note. Then OC2's positive KEPT once with `try-once` (a DRAFT's one run, the owner's Keep), and the door tags asked again | Each tag *"TAG HEAD AT (x, y, z) mm"* - D1's at Room 1's, as OC0 (6) put it, D2's near `6000,5000` - and `withoutLocation 0`; the text note *"the CENTRE OF ITS BOX IN ITS OWN VIEW 'Level 1'"*. Version 4 gave *"no position and no bounding box"* for all five. **After the kept move each door tag's head reads 1000 mm further east** - the answer follows the model. W1 asked the same way still *"RUNS from (0, 0, 0) to (8000, 0, 0) mm"*: model elements unchanged **STRUCK 2026-12-03 (R2, a cloud session, no Revit) - the run of 2026-11-16 in this group (Revit 2024) passed it, positive and negative; nothing was run again** |
| ~~**OC4**~~ | *`create-schedule` v4, [row 5b-1730](../fragment-issues/row-5b-1730.md). Batch, write, rolled back.* Positive: `listKind=keynote legend`, `fieldNames=Key Value, Keynote Text`, `scheduleName=OC Keynotes`. Negative: the same with `categoryId=Walls` | Positive `created` set, `madeAs` *"... with 2 column(s)"*, **`missingFields` EMPTY**, findings *"'Key Value' is already a column - Revit puts it in a keynote legend itself"* and the same for Keynote Text, and **no** *"created with NO columns"* line. Negative (`categoryId=Walls`) refused naming Keynote Tags, `created` null. Version 3 put both fields in `missingFields` and said NO columns. **By hand:** `listKind=sheets`, `fieldNames=none` still says *"created with NO columns"* - 0 is the real count there **STRUCK 2026-12-03 (R2, a cloud session, no Revit) - the run of 2026-11-16 in this group (Revit 2024) passed it, positive and negative; nothing was run again** |
| ~~**OC5**~~ | *`find-overlapping-tags` v2, [row 5b-1731](../fragment-issues/row-5b-1731.md). Batch, read.* Positive: `view=FloorPlan: Level 1`, `minOverlapMm=1`. Negative: `view=FloorPlan: Level 2` - nothing drawn on it | Positive `overModel` 2 or more: *"tag '<D2's tag>' over wall '...' (id W3) - on its poche"*, *"tag '<room tag>' crossed by a line"*, and the dimension's figure under a tag if OC0 (8) put it there - **read which**, the runner counts only. `pairs` 1 - D1's tag over Room 1's tag - and the first finding naming *"also against 6 wall(s), 1 line(s) and 1 dimension figure(s)"*. **Room tags are not on a wall**: a room tag reported *over wall* is the poche band too wide. Negative `overModel 0`, `pairs 0`. **By hand:** `annotationOnly=true` on Level 1 answers `overModel 0` and says walls, lines and dimensions were not compared - version 1's answer, named. **And the case the sign rests on, OC0 (11):** D3's tag, 50 mm clear of W6's interior face, is **NOT** reported over W6; `MOVE_ANNOTATION` it 100 mm onto the wall and it **is** - if the first is reported and the second is not, the location-line shift runs the wrong way: write that down. A door tag in its door opening is reported *across the wall's thickness*, by design **STRUCK 2026-12-03 (R2, a cloud session, no Revit) - the run of 2026-11-16 in this group (Revit 2024) failed version 2 as written, it was repaired the same day and re-run to a PASS, positive and negative; nothing was run again** |
| ~~**OC6**~~ | *`arrange-tags` v2, [row 5b-1732](../fragment-issues/row-5b-1732.md). Batch, write, rolled back.* Positive: *Door Tags, Room Tags* in `FloorPlan: Level 1` - D1's tag over Room 1's tag. Negative: *Room Tags* alone - two tags in two rooms, nothing clashing | Positive `moved` 1 or 2, **`notTags` EMPTY**, `stillOverlapping` empty. Version 1 put both room tags in `notTags` and moved nothing. Negative `moved 0`. **By hand, then:** the positive with `roomTagsStayPut=true` - Room 1's tag head exactly where it was (REPORT_LOCATION, OC3), its id in `keptInPlace`, D1's tag moved clear **STRUCK 2026-12-03 (R2, a cloud session, no Revit) - the run of 2026-11-16 in this group (Revit 2024) passed it, positive and negative; the card has since moved to version 4 (PROVEN 2026-11-26) - this check held on the version it asked for; nothing was run again** |
| **OC7** | *`filter-elements-by-category` v7, [row 5b-1736](../fragment-issues/row-5b-1736.md). Batch, read. RUN THIS FIRST.* Positive: `categories=Walls`, `inViewOnly=` OC0 (10)'s section, `cutByView=true`. Negative: `categories=Doors`, the same section, `cutByView=true` | Positive: W2, W4 and W5 - the walls the drawn section line crosses - with the finding *"Only what 'OC Section' CUTS ... the plane through (x, 2500, z) mm"*; **never W1, W3 or W6**, which run parallel to the cut. **The y in that finding must be the drawn line's 2500**: if it is not, the card reads the cut where Revit does not draw it - write down both readings, which settles row 5b-1801. The same call **without** `cutByView` finds more: it says what the section shows beyond. Negative `found 0` - the doors are in W1, W3 and W6, parallel to the cut. **By hand:** `cutByView=true` with `inViewOnly=FloorPlan: Level 1`, a detail view, and no view are each refused before anything is read **Proof read 2026-12-03 (R2, a cloud session, no Revit) - still owed.** the run of 2026-11-16 passed, but row 5b-1801 was NOT settled (where the hand-drawn section line sits was not measured) and a detail view was NOT RUN. |
| ~~**OC8**~~ | *`tag-elements-in-view` (PROVEN, unchanged) on OC7's selection - the job the field asked for. By hand, write, rolled back:* `validate tag-elements-in-view --write` after the setup chain `filter-elements-by-category` (`categories=Walls`, the section, `cutByView=true`) and `set-selection`, `view=` the section | Tags placed on the cut walls only, as many as OC7 found - none on a wall seen beyond the cut. Not a proof of `TAG_ELEMENTS_IN_VIEW`, which is PROVEN: the evidence that row 5b-1736's job is now one call **STRUCK 2026-12-03 (R2, a cloud session, no Revit) - the run of 2026-11-16 in this group (Revit 2024) is recorded Done: tagged 3, as many as OC7 found; nothing was run again** |

**Then Revit 2020** for OC1, OC2, OC4 and OC7, on a project made the same way from Revit 2020's
`US Metric\DefaultMetric.rte` - the releases that read a tag's leader through `LeaderEnd` rather than
`GetLeaderEnd`, and `TaggedLocalElementId` rather than `GetTaggedLocalElementIds`. A proof on 2024 is evidence
about 2024 only ([D-131](../decisions/D-131.md)): a 2020 run is `batch-prove --release 2020` once the cards are PROVEN.

### Results, 2026-11-16 - Revit 2024, session 18772

**Arranged (OC0):** `Heron OC Tags.rvt` built by Heron with main's PROVEN cards (`bb3235af`), lost once unsaved
and rebuilt. Walls 352514-352519 (W6 = 352519, *Generic - 200mm* type 398), doors 352520/352522/352523, rooms
352524/352526, door tags 352527 (D1, moved onto Room 1's tag at 2000,2500), 352528 (D2, on W3), 352529 (D3,
moved to 50 mm clear of W6's interior face: box top 8850, face 8900), room tags 352530/352531, dimension 352532,
text note 352533. **Three steps were not Heron's:** the detail line - `DRAW_FAMILY_DETAIL_LINES` refused
*"FloorPlan: Level 1"*, so the ceiling plan was renamed *Level 1 RCP* and the line drawn (row 5b-1826); W6's
Location Line - no card sets it, `WRITE_ELEMENT_PARAMETERS` refused without a reason (row 5b-1827), the owner
set it by hand, as **Finish Face: Interior**, not Exterior - still a location line off the centre; the section
*OC Section*, by hand as written. The owner also drew a second detail line (352661). The job ran from this
branch with the ids filled in a copy under `%TEMP%`.

| Row | Result |
|---|---|
| OC1, run 2026-11-16 | **PASS** - negative `moved 0`, `notModelElements [398]`, *"1 of the 2 element(s) handed in are not elements of the model ... (id 398) ... Nothing was moved"*; W6 not moved. By hand: W6 alone `moved 1`, `movedIds [352519]`. |
| OC2, run 2026-11-16 | **PASS** - `moved 4`, `unverified` empty, *"4 moved the whole offset, 0 part of it, 0 did not move, 0 could not be read back"*. By hand: D1 and its tag - the door `moved`, the tag `unverified` with *"moved FURTHER than the offset"*, never `partly`. The elevation marker 8142: **not refused**, but `unverified` *"could not be read back"* - [row 5b-1828](../fragment-issues/row-5b-1828.md). |
| OC3, run 2026-11-16 | **PASS** - tag heads *"TAG HEAD AT (2000, 2500, 0)"* (D1, on Room 1's) and *(6000, 5000, 0)*, room tags at their heads, the text note *"the CENTRE OF ITS BOX"*, `withoutLocation 0`, W1 *RUNS from (0, 0, 0) to (8000, 0, 0)*. OC2's positive **kept** with `try-once` on the owner's Keep: `moved 4`; the door tags then *(3000, 2500, 0)* and *(7000, 5000, 0)*, W1 unchanged. Tracking (D-53): *Walls* 6, *Door Tags* 3, *Text Notes* 1 - the record in `brain/proof-drafts/runs/report-location.json`. |
| OC4, run 2026-11-16 | **PASS** - `madeAs` *"... with 2 column(s)"*, `missingFields` empty, both *"is already a column"* lines, no *"created with NO columns"*; negative refused naming Keynote Tags. By hand: `listKind=sheets` *"created with NO columns"*. |
| OC5, run 2026-11-16 | **FAIL on version 2 as written, repaired here, then PASS.** The batch passed (`overModel 2`, `pairs 1`: D1's tag over Room 1's, D2's over W3 352516, Room 2's crossed by line 352688; Level 2 0/0) - **but the sign case failed**: D3's tag moved 100 mm onto W6 (box 8350-8950, W6's poche 8900-9100) was NOT reported, at `minOverlapMm` 1 or 0.1. Read through the API: W6's Location Line *Finish Face: Interior*, yet its `LocationCurve` still at y 9000 (the centre) and its faces at 8900 and 9100 - a Location Line changed in Properties after the wall was drawn **leaves the curve where it was**, so shifting the band by `GetOffsetForLocationLine` put it at 9000-9200, outside the wall. **Repaired** (still version 2, never proven): the band's middle is read from the wall's own exterior side face, the parameter only as a fallback; compiled for 2020, 2024 and 2027. Re-run: 50 mm clear **not** reported, 50 mm onto **reported** *"over wall 'Generic - 200mm' (id 352519)"*, and the batch PASS again on the repaired code. |
| OC6, run 2026-11-16 | **PASS** - `moved 2`, `notTags` empty, `stillOverlapping` empty; negative `moved 0`. By hand, `roomTagsStayPut=true`: `moved 1`, `keptInPlace [352530, 352531]`. |
| OC7, run 2026-11-16 | **PASS** - `found 3` walls (the card prints their type names, not ids; only W2, W4 and W5 run across the cut), *"Only what 'OC Section' CUTS ... the plane through (4056, 1948, 1500) mm"*; negative doors `found 0`. **Row 5b-1801 is NOT settled here:** the plane the card read is the section's `View.Origin`, read through the API as the same (4056, 1948, 1500), but where the hand-drawn line sits was not measured, and W2, W4 and W5 are cut at any y between 0 and 5000, so this run cannot tell the two apart. By hand: `cutByView=true` on *FloorPlan: Level 1* refused *"... is a FloorPlan view, not a section, so NOTHING was read"*, and with no view refused; without `cutByView` the section shows 5 walls. A detail view: NOT RUN. |
| OC8, run 2026-11-16 | **Done** - `tag-elements-in-view` on OC7's selection in *Section: OC Section*: `tagged 3`, as many as OC7 found. |

**Not run:** Revit 2020 (OC1, OC2, OC4, OC7).

## Ready to run (2026-12-09)

Written 2026-12-09 in a cloud session with **no Revit - NOT RUN**. `filter-elements-by-category` is PROVEN (version 7), so this is by hand. Nothing above is changed by it.

- **OC7 - where the drawn section line sits (settles row 5b-1801).** In "Heron OC Tags" (Revit 2024), open Level 1's plan and put an aligned dimension from W1's centre line to *OC Section*'s drawn line. **Write down** that figure and the y the card printed on 2026-11-16 (1948 mm). **PASS:** the two agree - the card reads the cut where Revit draws it. **FAIL:** they differ - row 5b-1801 is confirmed; write both readings on the row.
- **OC7 - a detail view.** Make a drafting/detail view (View > Drafting View), then type in a chat: *"select the walls cut by the view <that view's name>"*. **PASS:** refused before anything is read, naming the view kind. **FAIL:** anything found or selected.
- **OC7 on Revit 2020** is listed as not run in this group; it needs Heron OC Tags rebuilt on 2020 first - not arranged here.

### Ready to run (2026-12-09)

Prepared in a cloud session with no Revit (session J3); nothing below has been run. Issue #908.

**OC7 - where the section really cuts (settles row 5b-1801), Revit 2024.** Model: a saved scratch copy of
*Heron OC Tags.rvt* (`%TEMP%\heron-work\oc`, OC0); if it is gone, rebuild W1-W6 as OC0 (2) and draw
*OC Section* by hand as OC0 (10). `filter-elements-by-category` is PROVEN v7, so `batch-prove` says ALREADY: each
step is a hand read, nothing changes. From the Heron folder with `HERON_CLIENT_ID=heron-pc` and `< /dev/null`.

1. *Where the line is drawn.* In `FloorPlan: Level 1`, place an Aligned Dimension from W1's centreline to the
   *OC Section* line. Write down the figure (the drawn line's y). Delete the dimension (or Undo).
2. *Reading A - `View.Origin`.* In a Heron chat, *OC Section* open: "what are the settings of this view" - write down
   its "cuts through" point.
3. *Reading B - the plane v7 uses.*
   `python mcp/client/heron_bridge_client.py fragment filter-elements-by-category --set categories=Walls --set "inViewOnly=Section: OC Section" --set cutByView=true`
   - write down the y in "the plane through (x, y, z) mm".
4. *A detail view.* The same command with `inViewOnly=` a drafting or detail view the model has
   (OWNER: its name, as `<ViewType>: <Name>`). Pass: refused before anything is read. Fail: an answer.

Pass: the three y values agree (step 1 = step 2 = step 3), and step 3 finds W2, W4 and W5 only.
Fail: they differ - write all three down on this row; the card whose figure is not the drawn line's is the one
that reads the cut wrong (row 5b-1801 then names it for repair). The run of 2026-11-16 printed y = 1948 against a
line meant to be at 2500, so step 1 is the figure that decides.

**OC7 on Revit 2020** (with OC1, OC2, OC4 - "Not run" above): the same three steps on a Revit 2020 project made as OC0.
Pass and Fail as above.
