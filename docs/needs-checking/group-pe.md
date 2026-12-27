# Needs checking — Group PE

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone. **The
> register's rules, and every group's place in it, are on that page.** A new row for this group goes in
> this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads it back
> into the register for every tool that reads it, so a row here is seen exactly as it was seen there.

## Group PE - five cards changed for issues #950, #935, #1112 and #1114, and a read of the open models that answers whatever the pin - DRAFT until proved (2026-11-21)

**Tracked as GitHub issue [#974](https://github.com/Ajmalpshaik/Heron-AI/issues/974) since 2026-11-21** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Written back 2026-12-27, read on the card files - nothing was run in Revit.** Today: `create-sheets`
DRAFT, version 7; `apply-view-filter` PROVEN, version 4; `measure-distance` PROVEN, version 3;
`set-view-filter-categories` PROVEN, version 3; `report-open-documents` DRAFT, version 3;
`report-connectors` DRAFT, version 6. Where this page gives a card named here another status or version,
that was true when it was written. No check is struck by this: a card's proof is one recorded run, and each
row asks its own.

**Why:** one cloud session worked the rows of issues [#935](https://github.com/Ajmalpshaik/Heron-AI/issues/935),
[#950](https://github.com/Ajmalpshaik/Heron-AI/issues/950), [#935](https://github.com/Ajmalpshaik/Heron-AI/issues/935),
[#1082](https://github.com/Ajmalpshaik/Heron-AI/issues/1082), [#1112](https://github.com/Ajmalpshaik/Heron-AI/issues/1112)
and [#1114](https://github.com/Ajmalpshaik/Heron-AI/issues/1114) that need no Revit. Five cards' C# changed, so each is
**DRAFT** with its version raised until its check below runs and Ajmal PS signs (D-30); a proof already on a card is
kept there as the record:

- [`SET_VIEW_FILTER_CATEGORIES`](../../brain/fragments/set-view-filter-categories/fragment.yaml) **version 3**, was
  PROVEN v2 - `matchValue` *"has no value"* (or *"is blank"*) builds Revit's has-no-value rule, as `CREATE_VIEW_FILTER`
  has since 2026-11-01 ([row 5b-1364](../fragment-issues/section-5b-rows-1351-1375.md) item 1). Version 2 matched
  the three words as text.
- [`REPORT_CONNECTORS`](../../brain/fragments/report-connectors/fragment.yaml) **version 4**, was PROVEN v3 -
  `connectorMeasurements` (millimetres and a facing vector, one entry a number) and `connectorKinds`, keyed by element
  id and connector number (work-note item WN-4). The text outputs are unchanged.
- [`CREATE_SHEETS`](../../brain/fragments/create-sheets/fragment.yaml) **version 5**, DRAFT v4 before - with typed
  numbers, `titleBlockName` *placeholder* makes placeholder sheets (`ViewSheet.CreatePlaceholder`, work-note item
  WN-6). [Group OZ](group-oz.md) is still owed for version 4; run it first, then PE3.
- [`APPLY_VIEW_FILTER`](../../brain/fragments/apply-view-filter/fragment.yaml) **version 4** and
  [`MEASURE_DISTANCE`](../../brain/fragments/measure-distance/fragment.yaml) **version 2**, both DRAFT before - words
  only: one sentence in each named a retired card, now the live one ([row 5b-1363](../fragment-issues/section-5b-rows-1351-1375.md)
  item 4). [Group OR](group-or.md)'s OR27 is still owed for `APPLY_VIEW_FILTER` version 3.

And one change outside the cards: `revit_read` sends [`REPORT_OPEN_DOCUMENTS`](../../brain/fragments/report-open-documents/fragment.yaml)
aimed at no model, and its answer neither sets the chat's pin nor is refused by it ([row 5b-1887](../fragment-issues/row-5b-1887.md);
`mcp/server/heron_mcp_server.py`, `SESSION_READS`; `tests/test_read_door.py` section 15, red on the code before). The
card itself did not change. And `SET_MEP_JUSTIFICATION` lost the utterance *"set the mep offset"* ([row 5b-1918](../fragment-issues/row-5b-1918.md)),
measured on lexical and model here; the re-ranked backend was PE7's - [D-201](../decisions/D-201.md) (2026-11-26) removed it, and PE7 is now the PC's own `model`.

Written in a cloud container with no Revit; every fragment compiles on 2020 to 2027 (`tools/check-fragments-compile.py`,
2026-11-21). **Nothing here has run in Revit.**

**The model is a scratch copy, never a working model** - a SAVED copy of Project1 on Revit 2020 for PE1 to PE6 (it
has ducts, pipes and view filters); the copy MY1 / OZ1 arranges will do for PE3. Every run below is ROLLED BACK.
Every command line with `HERON_CLIENT_ID=heron-pc`, `--session <process id>` when two Revits are connected, and
`< /dev/null`, in PowerShell in the Heron folder; the long ones are written out under the table, by row.

**Matched to the recorded proofs, 2026-12-03 (session R5, a cloud session with no Revit; issue #974).** Each item below was read against its card as `main` (e6d56b1) holds it, and is struck only where a recorded run did the item's own case - positive and negative - or where the item says it is answered another way. Nothing was run on a model; no card, no proof and no signature was changed. Struck: PE7 (run today with `heron_lookup`, three answers on the identity route). Re-run on the card's current version: PE2 (`report-connectors` version 5), PE3 (`create-sheets` version 6), PE5 (`measure-distance` version 3, asked by Group QX's QX3). PE0, PE1, PE4 and PE6 stay owed; row 5b-2022, listed in issue #974, is not in this file and stays open.

| ID | Do this | Pass looks like |
|---|---|---|
| **PE0** | *Open.* Revit 2020, the scratch copy, Changes on at the ribbon. Record the name of one rule-based view filter whose categories all have Comments (if the copy has none, make one by hand in Manage, Filters and save the copy), and the ids of one round duct with both ends open, one rectangular duct and one lighting fixture with an electrical connector | The names and ids recorded here **Proof read 2026-12-03 (R5, a cloud session, no Revit) - STILL OWED.** Setup for PE1 and PE2; nothing recorded. |
| **PE1** | *`SET_VIEW_FILTER_CATEGORIES` version 3 - the D-30 pair, THE NEGATIVE FIRST.* The PE1 lines below: `matchValue` *"has no value Level 1"*, then *"has no value"*, then *"equals has no value"*, each with `parameterName` Comments | Negative: refused *"... "has no value" and "is blank" take nothing after them ..."*, changed empty, the filter unchanged in Manage, Filters. Positive: changed names the filter; readBack says *"Comments has no value"* and counts the elements whose Comments is empty. Third: readBack *"Comments equals 'has no value'"* - the words matched as text. **This fails on version 2**, which read the second as equals *"has no value"* **Proof read 2026-12-03 (R5, a cloud session, no Revit) - STILL OWED.** `set-view-filter-categories` is PROVEN at version 3 (2026-11-26, Revit 2020, *Night Rig 1126*), but its proof set categories on the filter *Domestic*; no `matchValue` "has no value" run is on record, so none of this item's three lines ran. |
| **PE2** | *`REPORT_CONNECTORS` version 4 - the D-30 pair.* The PE2 line below with PE0's three ids | Round duct: `connectorMeasurements` holds `<id>/1/diameterMm` and `<id>/2/diameterMm` at its size, `xMm` `yMm` `zMm` at each end and a facing vector of length 1 out of each end; `connectorKinds` `<id>/1` reads *"DomainHvac ..., Round"*. Rectangular: `widthMm` and `heightMm`, no `diameterMm`. **Negative - the fixture's electrical connector:** a `connectorKinds` entry with *"no profile"*, its position and facing, and **no** `diameterMm`, `widthMm` or `heightMm` - never a size of 0. Compare one duct's numbers with its Properties palette; `connectorSummary` and `findings` read as version 3's **Proof read 2026-12-03 (R5, a cloud session, no Revit) - RE-RUN ON NEW VERSION.** `report-connectors` is now version 5 and PROVEN (row 5b-2118, 2026-12-01; proof 2026-12-02, Revit 2020, *Heron Prove Project*). That proof read one placed unit: round and rectangular connectors, and an electrical connector as *"no profile, no size"*, with 35 `connectorMeasurements`. It did not use PE0's round duct, rectangular duct and lighting fixture, and nobody compared a duct's numbers with its Properties palette. Not struck. **RUN 2026-12-09, Revit 2024 (session 72052) - verdict PASS, NOT SIGNED: the sizes were not read.** On QY Rig 1209 (scratch, Revit 2024 MEP template) a round duct d300 and a rectangular duct 400x300 (Supply Air, both ends open) were drawn by `create-mep-runs`, and *M_Downlight - Round - LED* (1350351, from the Revit 2020 US Metric library) loaded and placed - all kept, scratch. `batch-prove --release 2024`, selection by category (`filter-elements-by-category` + `set-selection`) in place of typed ids: positive, Ducts and Lighting Fixtures - `connectorMeasurements` 36 entries, `connectorKinds` 5, the fixture's connector *size unreadable ... NOTHING PLUGGED IN*; negative, the 4 walls - `noConnectors` all 4, every dictionary 0 entries. The run record keeps only the counts, and the follow-up read to see each diameterMm / widthMm / heightMm was refused - another chat was using this Revit. **Owed:** the same read once Revit is free, the round duct's diameterMm and the rectangular duct's widthMm/heightMm checked, and the fixture's entry with no size; then sign. |
| **PE3** | *`CREATE_SHEETS` version 5, placeholders - THE NEGATIVE FIRST, after Group OZ.* The PE3 lines below: a number already in the register with `titleBlockName` placeholder; then PH-101 and PH-102 with two names; then the same with previewOnly true | Negative: the number in numberTaken, created empty, **the sheet count unchanged**. Positive: created two ids, numberedAs PH-101 and PH-102, namedAs the two names, noTitleblock false, findings *"2 sheet(s) were made as PLACEHOLDER sheets ..."*; in a sheet list schedule both show; neither has a title block or a view. **Record** where Revit shows a placeholder in the Project Browser, if anywhere. Preview: nothing new, findings *"PREVIEW - nothing was kept. 2 of 2 number(s) would be made"* and the placeholder line with *"would be"* **Proof read 2026-12-03 (R5, a cloud session, no Revit) - RE-RUN ON NEW VERSION.** `create-sheets` is now version 6 and PROVEN (signed 2026-11-26, Revit 2020, *Night Rig 1126*). Its proof's positive is this item's: PH-101 and PH-102, names *HERON PLACEHOLDER 1* and *2*, `titleBlockName` placeholder - `created` 2, *"2 sheet(s) were made as PLACEHOLDER sheets"*. Not run: the taken-number negative (this item's first line), the preview, and where Revit shows a placeholder. Its negative was an unloaded title block instead (row 5b-2096). Group OZ, which this item waits on, is also open. **RUN 2026-12-09 night, Revit 2024 (session 72052, add-in 0.5.0.0), QY Rig 1209 (a scratch project from Revit 2024's MEP template, not Group OZ's Project1 copy - PH-900 kept there first as the taken number), `batch-prove --release 2024` on a copy of j20-pe3 with PH-900 typed, rolled back - PASS.** Negative: `created` 0, `numberTaken` [PH-900]. Positive: `created` 2, `numberedAs` 2, *"2 sheet(s) were made as PLACEHOLDER sheets"*. Signed by Ajmal PS on his standing word as `create-sheets`' Revit 2024 entry of `proof.releases`. Not run: the previewOnly line and the Project Browser look. |
| **PE4** | *`APPLY_VIEW_FILTER` version 4's one sentence.* The PE4 line below - no filter given | refused, nothing changed. **Record** who refused: the add-in's binder (the card's `filter` is not optional), naming `filter` - then the card's own sentence cannot be reached this way and that is written here - or the card, its sentence naming CREATE_VIEW_FILTER and *"UPDATE_SAVED_SET with mode create"*, never CREATE_SELECTION_FILTER. Group OR's OR27 is the card's own pair **Proof read 2026-12-03 (R5, a cloud session, no Revit) - STILL OWED.** `apply-view-filter` is still version 4 and PROVEN (2026-11-26, Revit 2020), but its negative was a filter that could not go on *Project View*, not a call with no filter given; nobody has recorded who refused it. |
| ~~**PE5**~~ | *`MEASURE_DISTANCE` version 2 - the pair.* Two ducts that touch end to end, then two that are 500 mm apart - the PE5 lines below | Touching: straightMm 0 and the finding naming FIND_CLASHES *"... though it counts touching as clashing too"*, never SELECT_TOUCHING. Apart: about 500 and no such sentence **Proof read 2026-12-03 (R5, a cloud session, no Revit) - RE-RUN ON NEW VERSION.** `measure-distance` is now version 3 and PROVEN (2026-11-26, Revit 2020), and the item is asked of version 3 by [Group QX](group-qx.md)'s QX3 (see the note under the command lines). The proof's measure was two walls 4795 mm apart and the same element twice, not touching ducts; QX3 is not struck. OBSOLETE 2026-12-09 (A17, a cloud session, no Revit) - version 2's pair could not be arranged (row 5b-1970), and the same sentence is asked of `measure-distance` version 3 (PROVEN, 2026-11-26) by [Group QX](group-qx.md)'s QX3, still owed there (issue #906) - this file's own note under the command lines says *"PE5 is now asked of version 3 by Group QX's QX3, and settled there"*. Struck as moved, not as passed. |
| **PE6** | *A read of the open models after the pinned one is closed* ([row 5b-1887](../fragment-issues/row-5b-1887.md)). In a chat with Heron, after the copy and a scratch family are both open: pin the chat to the family (`revit_use_this_model` with it in front), save and close the family, then ask `revit_read` for `REPORT_OPEN_DOCUMENTS` | It answers, listing the copy and not the family, with the line *"It reads every model open in this Revit, whichever one this chat is working on; the model this chat is pinned to is unchanged."* **Negative:** then `revit_read` of a read that is about one model - `REPORT_LEVEL_ELEVATIONS` - is still refused *"No open model saved at ..."* naming the closed family: the pin did not slide onto the copy (Constitution Article 12a). On version 3's server the first was refused the same way **Proof read 2026-12-03 (R5, a cloud session, no Revit) - STILL OWED.** No run on record. `report-open-documents` is DRAFT version 3 with no proof. Row 5b-2022 (the same read after a hand Save As) is open in issue #974 and is not in this file. |
| ~~**PE7**~~ | *Routing on the owner's PC, on `model` (re-pointed 2026-11-26: this row asked for model with the re-ranker, and [D-201](../decisions/D-201.md) removed it)* ([row 5b-1918](../fragment-issues/row-5b-1918.md)). `heron_lookup` of *"set the mep offset"*, *"line these runs up on their tops"*, *"set the justification on these ducts"* *(Re-pointed again 2026-11-26: [D-203](../decisions/D-203.md) removed `model` as well, so the PC ranks on `lexical`, the one search every PC and CI share - the run owed is on `lexical`, and its search half is the same answer in any checkout of the same commit.)* | **Record** where each lands. The first must not be `SET_MEP_JUSTIFICATION`; the other two must be. On lexical and model here (2026-11-21) the first moved to `SET_ROOM_LIMITS` and `OFFSET_MEP_SECTION` - neither sets a run's offset, which is row 5b-1944's gap, not this check's **Proof read 2026-12-03 (R5, a cloud session, no Revit) - PASSED - run 2026-12-03 (R5, a cloud session, no Revit), on `main` e6d56b1.** `heron_lookup` of *"set the mep offset"* answers `WRITE_ELEMENT_PARAMETERS` (not `SET_MEP_JUSTIFICATION`); *"line these runs up on their tops"* and *"set the justification on these ducts"* both answer `SET_MEP_JUSTIFICATION` (PROVEN). All three came back on the identity route - the sentences are declared on those two cards (`write-element-parameters` since row 5b-1944, `set-mep-justification` always) - so the built-in search ([D-203](../decisions/D-203.md)) was not asked, and the answer is the same on any PC at this commit. |
| **PE8** | *[Row 5b-1364](../fragment-issues/section-5b-rows-1351-1375.md) item 4, written 2026-12-04 (issue [#950](https://github.com/Ajmalpshaik/Heron-AI/issues/950)) - the binder's absent `IList<View>`, LOCAL, Revit 2020, the add-in from `main`.* `FIND_VIEWS` for two views not on any sheet, then `PLACE_VIEW_ON_SHEET` with `views` LEFT OUT, the sheet given and the two views handed on as `elements`. **Negative:** `PLACE_VIEW_ON_SHEET` with `views` left out and nothing handed on. Discard both | Positive: `placed` holds 2 viewport ids - the views came from `elements` (`HeronBindingNote.AbsentValue` bound `views` empty, the card took them from `elements`). Negative: nothing placed, `noViews` true or a refusal naming the views to give - never *"NOTHING WAS BOUND"* naming `views`. **FAIL:** the binder refuses `views` by name in either run - the add-in is older than the rule, or the rule is wrong |
| **PE9** | *Row 5b-1364 item 4 - does "has no value" catch a text parameter typed and then CLEARED? LOCAL, Revit 2020.* Three ducts: Comments never typed; Comments typed *X* and then deleted in Properties; Comments *X*. `CREATE_VIEW_FILTER` categoryIds Ducts, parameterName Comments, matchValue *has no value*, applied to a plan with a colour. Discard | **Record** which of the three the filter colours. The first must be caught and the third (**the negative**) must not. The second is the question: caught - Revit holds a cleared text as no value and the card's words are true; not caught - Revit holds it as an empty text, and that is a new row (the card's words promise *"elements whose parameter holds no value"*) |
| **PE10** | *Row 5b-1364 item 4 - does every release take the has-no-value rule in a filter? LOCAL.* PE9's first and third ducts and the same call, on Revit 2020 and on every later release the owner has installed (2024 at least) | On each release: the filter made, Manage, Filters shows the rule *Comments has no value*, the first duct caught and the third not (**the negative**). **Record** the releases run. **FAIL:** a release that refuses the rule, or shows it as *equals* - a new row |

### Ready to run (2026-12-09)

Written 2026-12-09 by session J20, a cloud session with **no Revit - nothing below has run.** Every card here but
`report-open-documents` is PROVEN on **Revit 2020**, so the job files run on **Revit 2024** with `--release 2024`
(D-131). Open Group PE's saved Project1 copy in Revit 2024 **as a copy** (never upgrade the Revit 2020 file),
*Ask to Keep* off.

**PE0 - the owner's eyes, first.** In the copy, write into PE0's row: one rule-based filter whose categories all
have Comments (Manage > Filters); the ids of one round duct with both ends open, one rectangular duct, one lighting
fixture with an electrical connector, and one wall. In the chat: *"What is selected?"* after picking each, gives the id.

**PE1 - Revit 2024, a NEW project from Revit 2024's Systems template** (unsaved, so it is *Project1*). Check Manage >
Filters lists **Domestic** first - if it does not, the job cannot run as written; say so on PE1's row.

```text
python tools/batch-prove.py tools/jobs/pe-project1-systems-revit2020-2026-11-21.yaml --release 2024 --only set-view-filter-categories --session <pid>
```

Pass: negative *"has no value Level 1"* refused *"... "has no value" and "is blank" take nothing after them ..."*,
`changed` empty; positive `readBack` *"Comments has no value"*. Then the third line in the chat: *"Set the Domestic
filter's rule to Comments equals has no value"* - pass: readBack *"Comments equals 'has no value'"*; press
**Discard**. Fail: the second reads as *equals*.

**PE2 - Revit 2024, after PE0.** Type PE0's three ids and the wall's id into
`tools/jobs/j20-pe2-report-connectors-revit2024-2026-12-09.yaml` in place of the two `FILL IN` (its dry run
refuses until then), the copy in front:

```text
python tools/batch-prove.py tools/jobs/j20-pe2-report-connectors-revit2024-2026-12-09.yaml --release 2024 --session <pid>
```

Pass: as the file's note - the round duct's `diameterMm`, the rectangular duct's `widthMm`/`heightMm`, the fixture
*"no profile"* with no size, the wall in `noConnectors`; binding note `elements from the selection (3)`. Then click
one duct and **compare its size with the Properties palette**.

**PE3 - Revit 2024, Group OZ's copy, after Group OZ.** Type one sheet number the copy already has into
`tools/jobs/j20-pe3-create-sheets-taken-number-revit2024-2026-12-09.yaml` in place of `FILL IN`, then:

```text
python tools/batch-prove.py tools/jobs/j20-pe3-create-sheets-taken-number-revit2024-2026-12-09.yaml --release 2024 --session <pid>
```

Pass: the taken number in `numberTaken`, `created` empty, sheet count unchanged; PH-101 and PH-102 created as
placeholders. Then in the chat: *"Preview making placeholder sheets PH-101 and PH-102 named HERON PLACEHOLDER 1 and
HERON PLACEHOLDER 2"* - pass: *"PREVIEW - nothing was kept. 2 of 2 number(s) would be made"*. Then the same without
"Preview", press **Keep**, and **look**: a sheet list schedule shows both; write down where the Project Browser shows
them (if anywhere); then **Undo** once and check both are gone.

**PE4 - the chat:** *"Apply a view filter to the view Level 1"* (no filter named). Pass: refused, nothing changed.
**Write down who refused** - Heron's binder naming `filter`, or the card's sentence naming CREATE_VIEW_FILTER and
*"UPDATE_SAVED_SET with mode create"*. Fail: CREATE_SELECTION_FILTER named, or anything applied.

**PE6 and row 5b-2022 - the chat, Revit 2024.** PE6: open the copy and a new scratch family; with the family in front,
*"Use this model"*; save and close the family; then *"What models are open?"* Pass: the copy listed, not the family,
and *"... the model this chat is pinned to is unchanged."* Then *"What are the level elevations?"* - pass: refused
*"No open model saved at ..."* naming the closed family. 5b-2022: a NEW project (never saved), *"Use this model"*,
then save it by hand as `heron-j20-renamed`, then *"What models are open?"* - pass: it answers; then *"What are the
level elevations?"* - pass: refused, **saying the model was renamed**. Fail: the open-models read refused, or the pin
sliding onto another model.

**PE8 - LOCAL, Revit 2020, the add-in from `main`, in the chat on the copy:** *"Find two views that are not on any
sheet, then place them on sheet <a sheet number>"* - pass: `placed` holds 2 viewport ids; **Discard**. Then *"Place
views on sheet <the same number>"* with nothing found first - pass: nothing placed, `noViews` true or a refusal
naming the views to give. Fail: *"NOTHING WAS BOUND"* naming `views`.

**PE9 and PE10 - LOCAL, the owner's eyes.** Draw three ducts in a plan: Comments never typed; Comments typed *X* then
deleted; Comments *X*. *"Make a view filter for Ducts where Comments has no value, and colour it red in this view."*
**Look:** which ducts turn red. Pass: the first red, the third not; write down the second (the question). **Discard.**
PE10: the same on Revit 2020 and on 2024 - Manage > Filters must show *Comments has no value*, not *equals*.

### The command lines, by row

Each is ONE line in PowerShell; it is broken here only to be read. Put PE0's names and ids in.

**PE1** - negative, then the two positives:

```text
python mcp/client/heron_bridge_client.py fragment set-view-filter-categories --write
  --set "filterNames=<PE0's filter>" --set "parameterName=Comments" --set "matchValue=has no value Level 1"
python mcp/client/heron_bridge_client.py fragment set-view-filter-categories --write
  --set "filterNames=<PE0's filter>" --set "parameterName=Comments" --set "matchValue=has no value"
python mcp/client/heron_bridge_client.py fragment set-view-filter-categories --write
  --set "filterNames=<PE0's filter>" --set "parameterName=Comments" --set "matchValue=equals has no value"
```

**PE2:**

```text
python mcp/client/heron_bridge_client.py fragment report-connectors
```

**First SELECT the round duct, the rectangular duct and the fixture in Revit, then run it with no `--set`.** `elements` is not a typed input: the card reads the Revit selection, and a typed list of ids is never read - nothing says it was dropped (row 5b-1971). Or arrange them with a setup step: `filter-elements-by-id` with `elementIds` typed.

**PE3** - negative, positive, preview:

```text
python mcp/client/heron_bridge_client.py fragment create-sheets --write --set "numbers=<a number in the register>"
  --set "names=HERON PH TAKEN" --set "titleBlockName=placeholder"
python mcp/client/heron_bridge_client.py fragment create-sheets --write --set "numbers=PH-101,PH-102"
  --set "names=HERON PLACEHOLDER 1,HERON PLACEHOLDER 2" --set "titleBlockName=placeholder"
python mcp/client/heron_bridge_client.py fragment create-sheets --write --set "numbers=PH-101,PH-102"
  --set "names=HERON PLACEHOLDER 1,HERON PLACEHOLDER 2" --set "titleBlockName=placeholder" --set "previewOnly=true"
```

**PE4:**

```text
python mcp/client/heron_bridge_client.py fragment apply-view-filter --write --set "view=<a floor plan>"
```

**PE5** - touching, then apart. **Version 2 could not be arranged (row 5b-1970):** `first` and `second` were single-element needs, and the only word that bound one, `selected`, bound one duct to both. **Version 3 (2026-11-26, [row 5b-2006](../fragment-issues/row-5b-2006.md)) takes the two selected in Revit, or two ids typed in `elementIds`**, and keeps this sentence - so PE5 is now asked of version 3 by [Group QX](group-qx.md)'s QX3, and settled there. The two lines, as version 3 takes them:

```text
python mcp/client/heron_bridge_client.py fragment measure-distance --set "elementIds=<duct A>, <duct B touching A>"
python mcp/client/heron_bridge_client.py fragment measure-distance --set "elementIds=<duct A>, <duct C 500 mm away>"
```
