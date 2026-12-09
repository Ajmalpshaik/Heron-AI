# Needs checking — Group NR

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone. **The
> register's rules, and every group's place in it, are on that page.** A new row for this group goes in
> this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads it back
> into the register for every tool that reads it, so a row here is seen exactly as it was seen there.

## Group NR - three everyday MEP jobs given a method, none run in Revit: annotate a view, colour a view by system, spaces and zones from the architect's link (2026-11-12)

**Tracked as GitHub issue [#1002](https://github.com/Ajmalpshaik/Heron-AI/issues/1002) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Reconciled against main 2026-12-03 (R3, a cloud session, no Revit; nothing was run).** NR3, NR4, NR5, NR7, NR8, NR11 and NR12 are struck: this file's run records (2026-11-14 onward, Revit 2020, `P1102 MEP NR` and `NR Spaces Host`) mark each as PASS or as learned as asked. NR1 failed as written and NR2, NR6, NR9 and NR10 are still owed.

Three jobs a services modeller does every week had every capability and no method, so a chat was handed one
card at a time and had to work the order out. Each is a method now, written on 2026-11-12 in a cloud
container from the cards' own contracts and, where a step turns on it, their C#:
[`annotate-a-view`](../../brain/skills/annotate-a-view.yaml),
[`system-colours`](../../brain/skills/system-colours.yaml) and
[`hvac-spaces-and-zones`](../../brain/skills/hvac-spaces-and-zones.yaml). No new capability and no new
tool. **None of the rows below has run.** Each method stays DRAFT until its own rows have.

| What the methods rest on, and it is not yet seen | Read from | Row |
|---|---|---|
| A filter of tag categories hands `ARRANGE_TAGS` its tags, and a second overlap read comes back clear - with the gap sent in MODEL millimetres, the paper gap times the view's scale ([row 5b-240](../fragment-issues/section-5b-rows-226-250.md), open) | the cards' contracts and proof records - each proof ran one tag category a call - and `ARRANGE_TAGS`' C# | NR1, NR2, NR3 |
| `CREATE_VIEW_FILTER` with `perValue` puts one filter a value on the view in its own colour, skips a name the project has, and `COPY_VIEW_FILTERS` carries the colours | the card's C# | NR4, NR5 |
| What a view whose template holds its filters answers | not known - `REPORT_VIEW_FILTERS` stops the method before it | NR5 |
| Spaces made from a link that is Room Bounding and KEPT read back with an area ([row 5b-1125](../fragment-issues/section-5b-rows-1101-1125.md): the proof's spaces had none, inside a change that was rolled back) | the card's proof | NR7, NR8 |
| With a phase that is not the model's last, a second run does not see the first one's spaces ([row 5b-1589](../fragment-issues/row-5b-1589.md)) | the card's C# and Revit's API reference | NR9 |

**The PC, on the Revit release the owner works in. A SAVED scratch copy of a services model with ducts on at
least three systems, and for NR7 to NR11 an architect's model linked into it with placed, numbered rooms on
two levels - never the owner's own file.** The owner has Changes on, and *Ask to Keep* ON so that every
change is asked - it is OFF on a PC as installed (D-138), so turn it on in Heron's Settings first; NR12 is
the one row run with it off. **Press
Discard at every Keep or Discard box unless the row says Keep**; a row that keeps says when to Undo. Each
run is asked in a chat, so that what is measured is what a modeller would get.

A row that comes out differently from *Look for* is a finding: say what Revit answered, word for word, and
correct the method's step - and the FRAGMENT-ISSUES row, where one is named - that it contradicts. Nothing
in a row is changed to make it pass.

| # | Run | Look for |
|---|---|---|
| **NR1** | *Annotate, as the method gives it.* Open a services plan at 1:100 with ducts, some tagged by hand and two tags dragged on top of each other. In a new chat: *"tag everything in this view for issue"*, answering what it asks - Ducts and Air Terminals, the project's default tags, no leader, a 2 mm overlap, a 2 mm gap between tags on the paper. Press **Keep** at each box; look at the plan; then Undo each entry | The chat reads `heron_method` `annotate-a-view` before its first step, and `revit_health` for how *Ask to Keep* stands. It asks the view, the categories, the tag type, the leader and every gap, and assumes none. It says how many are untagged BEFORE it tags - `FIND_UNTAGGED_ELEMENTS`' `elements`, with the ones tagged by hand in its `alreadyTagged`. `TAG_ELEMENTS_IN_VIEW` then answers `tagged` with that number and `alreadyTagged 0` - it was handed only the untagged - and `tagTypesUsed` one line a category. `FIND_OVERLAPPING_TAGS` names the dragged pair. **The chat sends `ARRANGE_TAGS` `minGapMm=2`, the paper figure as given** - since ARRANGE_TAGS version 3 (2026-11-20, row 5b-240) the card multiplies it by the view's scale itself; until then this check asked for 200; the same read then answers `pairs 0`, and the two tags sit about 2 mm apart on the sheet. A step it skipped, a value it assumed, or a gap sent multiplied by the scale is the finding |
| **NR2** | *Negative - nothing to do.* On the plan NR1 left tagged (do not Undo NR1's tagging first): **(a)** `revit_read` FILTER_ELEMENTS_BY_CATEGORY for the same categories in that plan, then `revit_read` FIND_UNTAGGED_ELEMENTS with `expect_from` naming it. **(b)** The filter again, then `revit_change` TAG_ELEMENTS_IN_VIEW with `expect_from` naming the FILTER - the whole category, tagged or not. **(c)** In a project with no Flex Duct tag family loaded, the same two calls as (b) on a view of flex ducts. **(d)** `revit_change` ARRANGE_TAGS on NR1's plan with `minGapMm=2` - the paper figure, unscaled. *Since ARRANGE_TAGS version 3 (2026-11-20) this is the right figure, not a negative: its run is Group OQ's OQ1* | **(a)** `elements` is empty and `alreadyTagged` holds every element. **(b)** `tagged 0`, `alreadyTagged` every element - no second tag on any duct. **(c)** The flex ducts come back in `notTagged`, and `notTaggedWhy` says no tag family for that category is loaded. Nothing is placed in any of the three. **(d)** The two tags are moved until their boxes just clear and no further - no gap anybody can see on the sheet (row 5b-240, seen); write down `moved` and measure the gap on the plan. Not predicted: what the tag call answers when it is sent straight after (a), with nothing left untagged to hand it - write it down |
| ~~**NR3**~~ | *Several tag categories in one filter.* On a plan with duct tags and pipe tags, `revit_read` FILTER_ELEMENTS_BY_CATEGORY with `categories=Duct Tags, Pipe Tags` and `inViewOnly` the plan; then `revit_change` ARRANGE_TAGS with `expect_from` naming it | Not predicted: the method's step 4 gives one tag category a call, `categoryName=Duct Tags`, because that is how the cards' own proofs ran. Write down whether the two-category filter binds and whether `ARRANGE_TAGS` takes its result; if it does, step 4 may say so **PASSED - matched 2026-12-03 (R3, a cloud session, no Revit) to the result already recorded; nothing was run again.** Recorded in this file: *NR3: Learned, as asked* - a two-category filter binds and `ARRANGE_TAGS` takes it, but spaces every tag by one gap (row 5b-1652 holds the defect). |
| ~~**NR4**~~ | *Colour by system, the filters.* On a plan with ducts on three systems and none of them filtered: *"give every system its own colour and put the same on the other drawings"*, answering System Classification, a prefix `NR - `, Heron's colours, and one other plan. Press **Keep** at each box; look at both plans | The chat reads `heron_method` `system-colours`. `REPORT_VIEW_FILTERS` and `REPORT_FILTERABLE_PARAMETERS` run before any change. `CREATE_VIEW_FILTER` answers one filter a value, named `NR - ` and the value, each a different colour on the plan, and `readBack` lists each with its rule, its count and its colour - compare three of them with Visibility/Graphics > Filters. `TEST_VIEW_FILTER_MATCH` matches the ducts of that system. After `COPY_VIEW_FILTERS` the second plan shows the same colours **PASSED - matched 2026-12-03 (R3, a cloud session, no Revit) to the result already recorded; nothing was run again.** Recorded in this file: *NR4: PASS*, with the naming slip noted there (Revit 2020, 2026-11-14). |
| ~~**NR5**~~ | *Negative - what is refused or skipped.* **(a)** NR4's `CREATE_VIEW_FILTER` call again on the same plan. **(b)** The same call with `colour=255,0,0` added. **(c)** Give a third plan a view template that includes Filters; `revit_read` REPORT_VIEW_FILTERS with that plan; then `revit_change` COPY_VIEW_FILTERS from NR4's plan to it, with `onlyFilterNamed=` typed empty. **(d)** On purpose, to learn what the method stops short of: NR4's `CREATE_VIEW_FILTER` call with `view` that third plan and a new prefix. Undo afterwards. **(e)** (c)'s copy to an ordinary plan, with `onlyFilterNamed` left out of the call | **(a)** Nothing is made: every name is in `alreadyExists`. **(b)** Refused before anything is made - one colour for every value. **(c)** The read answers `templateOwned` true, with a line in `findings` naming the plan and its template; the copy answers it in `blockedByTemplate` and changes nothing on it. **(d)** NOT PREDICTED - write down every word: whether the filters are made in the project, whether they reach the plan, and what the answer says. The method's step 1 is corrected from this row. **(e)** `COPY_VIEW_FILTERS` with `onlyFilterNamed` left out altogether is refused and copies nothing (row 5b-227) **PASSED - matched 2026-12-03 (R3, a cloud session, no Revit) to the result already recorded; nothing was run again.** Recorded in this file: NR5 (a) to (e) PASS - the same call again left every filter as it was, one colour for all was refused, a template-owned view was reported, `onlyFilterNamed` left out was refused. |
| **NR6** | *The one-off, and what the reset does and does not take back.* On a fourth plan showing insulated ducts, first override ONE duct by hand (right-click > Override Graphics in View > By Element, a thick red line). Then `revit_change` COLOR_BY_PARAMETER after a filter of `Ducts, Duct Fittings`, `parameterName=System Name`, `colourBand=pastel`; press **Keep**. Then the same filter and RESET_GRAPHIC_OVERRIDES with `expect_from` naming it; press **Keep**. Then a filter of `Ducts, Duct Fittings, Duct Insulations, Duct Linings` and the reset again; press **Keep** | `coloured` is the number of ducts and fittings, `wrapsFollowed` the insulation coloured with them, `legend` one line a system with its colour, and the plan shows them. No filter is added to the project (Manage > Filters is as it was). After the FIRST reset the ducts are plain and **their insulation is still coloured**; the duct overridden by hand has lost its red line too. After the second the insulation is plain. In a chat, the method asks for a yes before the reset and says both things first |
| ~~**NR7**~~ | *Spaces from the link, kept - the run row 5b-1125 says is missing.* The architect's link loaded, its Room Bounding OFF, no spaces in the model, Area and Volume Computations on *Areas only*. *"set up the spaces and zones from the architect's link"*, answering the link, the last phase, the level above at -300, one zone a level, the project's space tag. Press **Keep** at every box; do not Undo until NR8 is read | The chat reads `heron_method` `hvac-spaces-and-zones`, and asks for a yes to making THAT link Room Bounding, by name, before `SET_LINK_ROOM_BOUNDING` (Article 7). `SYNC_SPACES_WITH_LINKED_ROOMS` is sent with `updateNames=false` and answers `created` equal to the link's placed rooms, each line naming its level, and **no line says NO AREA**. Before `SET_ROOM_LIMITS` the chat says how many spaces the level has and asks for a yes; the call answers `changed` for every space. `CREATE_HVAC_ZONE` answers `added` for each, and its `refused` is read out even when empty. Each space carries a space tag on its plan. **`REPORT_AREA_VOLUME_COMPUTATIONS` answers *Areas only* and the chat says every volume will read nothing because of that setting, not because of the spaces**; `REPORT_ROOM_SPACE_DATA` then gives every space an area, and the numbers and names are the architect's. Switch to *Areas and Volumes* by hand and read again: every space has a volume. If a space reads NO AREA with the link Room Bounding and kept, that is the finding row 5b-1125 is waiting for **PASSED - matched 2026-12-03 (R3, a cloud session, no Revit) to the result already recorded; nothing was run again.** Recorded in this file: *NR7: PASS*, with row 5b-1653 (the method's sentence about the template), on `NR Spaces Host`, Revit 2020. |
| ~~**NR8**~~ | *Negative - four refusals and the no-area line.* On a fresh scratch copy: **(a)** `SYNC_SPACES_WITH_LINKED_ROOMS` with `linkName=No Such Link`. **(b)** With a second Revit link loaded and `linkName` empty. **(c)** With the architect's link placed a second time (copy the placed link in a plan) and `linkName` the file's name. **(d)** One copy again, the link's Room Bounding OFF and its name given; press **Keep**, read the answer, then Undo | **(a)** *No loaded link is named "No Such Link", so NOTHING WAS MADE*, and the loaded links by name. **(b)** Refused, both links named, nothing made. **(c)** Refused: two loaded links answer to that name, each printed whole - `file.rvt : N : location ...` - and nothing made; sent again with one of those whole names, it runs. **(d)** `created` counts every room AND a line for each says the space reads back with NO AREA - the reason the method puts Room Bounding first and stops on that line. After Undo, `revit_rooms` counts no spaces **PASSED - matched 2026-12-03 (R3, a cloud session, no Revit) to the result already recorded; nothing was run again.** Recorded in this file: NR8 (a) to (c), the refusals and the no-area line, run on `NR Spaces Host`, Revit 2020. |
| **NR9** | *The phase (row 5b-1589).* A scratch copy whose model has two phases, the architect's rooms in the link's last phase. `SYNC_SPACES_WITH_LINKED_ROOMS` with `phaseName` the FIRST phase; press **Keep**. Then the same call again; press **Keep**. Read `revit_rooms`, then Undo both | NOT PREDICTED for the second run - write down every word. Read off the code: the first run makes a space a room in the first phase; the second does not find them (it looks in the last phase), answers `alreadyMatching 0`, and asks Revit for each space again - whether Revit makes a second one or refuses is what this row is for. If the second run answers `alreadyMatching` equal to the rooms, row 5b-1589 is wrong: correct it and the method's step 4 |
| **NR10** | *A space that is already in a zone, and a zone name that is taken.* After NR7: **(a)** `CREATE_HVAC_ZONE` with a new `zoneName` and two spaces that NR7 put in another zone. Press **Keep**, look at both zones in the System Browser, Undo. **(b)** `CREATE_HVAC_ZONE` with the `zoneName` of a zone NR7 made and one space; press **Keep**, look, Undo. Where a Revit 2027 is at hand, (a) there | **(a)** `added 2`, and `movedFromAnotherZone` names both spaces; the first zone has lost them. **(b)** *(Expectation changed 2026-11-20 with `CREATE_HVAC_ZONE` version 2, [row 5b-1654](../fragment-issues/row-5b-1654.md): version 1 made a second zone of the same name on Revit 2020. The re-run is [Group OR](group-or.md).)* Refused before anything is made - no zone, `added 0`, no space moved - and `refused` names the zone that already has the name. In a chat the method reads that line out. On Revit 2027 no zone is made and the answer says, in plain words, that this release has no call for it - write the sentence down |
| ~~**NR11**~~ | *The architect's model changes.* In the architect's file rename one room, delete one, add one; reload the link by hand. Then, in the chat, *"the architect's rooms have changed - bring the spaces up to date"*; say yes to the rename when asked; press **Keep** at each box | The first call is sent with `updateNames=false`: the renamed room's line says its space DIFFERS and was left; `created 1` for the new room; `orphans` names the space over the deleted room, and that space is still in the model. The chat reads the DIFFERS line out and asks for a yes for that rename; only then the second call, `updateNames=true`, answering `renamed 1`. No space is deleted by either run, and the new space is put in no zone - the chat says the modeller adds it to its zone in Revit **PASSED - matched 2026-12-03 (R3, a cloud session, no Revit) to the result already recorded; nothing was run again.** Recorded in this file: NR11 run on `NR Spaces Host 2` - the architect's link changed (rename, delete, add) and the spaces brought up to date, Revit 2020. |
| ~~**NR12**~~ | *Ask to Keep OFF - how a PC stands as installed.* Turn *Ask to Keep* off in Heron's Settings. On an untagged services plan, in a new chat: *"tag everything in this view for issue"*, ducts only, the project's default tag. Then Undo once, and turn *Ask to Keep* back on | `revit_health` says, under that Revit, that it will NOT ask (Group NP - built, not yet run in Revit; if its line cannot say, the chat asks the modeller instead, and that is written down). The chat tells the modeller BEFORE the tag call that the tags will be kept at once. **No box opens**: the tags are on the plan when the call answers, the answer says the change was KEPT, Revit's Undo list holds one new entry and one Undo takes every tag off. The chat makes no second change to reverse the first **PASSED - matched 2026-12-03 (R3, a cloud session, no Revit) to the result already recorded; nothing was run again.** Recorded in this file: *NR12: PASS* - Ask to Keep off, a new chat, the plan tagged and undone. |

**Then** the group closes method by method: `annotate-a-view` on NR1 to NR3, `system-colours` on NR4 to
NR6, `hvac-spaces-and-zones` on NR7 to NR11, and NR12 for all three - NR10's 2027 half and NR9 where a second phase is at hand,
otherwise NOT RUN, and say so. **Nothing in a card is edited from this group without a recorded run**; what
NR9 shows goes to row 5b-1589, and what NR7 shows to row 5b-1125.

### Run record - 2026-11-14, NR4 on the laptop, Revit 2020

Revit 2020, session 30228, the add-in rebuilt from this branch (main at 0b4ea659 merged; PR #868's Activity pane
and pipe hardening in it) and deployed that day; the model **P1102 MEP NR**, a fresh copy of Revit 2020's
`rme_advanced_sample_project.rvt` under `%TEMP%\heron-work\prove-1102`. Ask to Keep ON, the owner at Revit
pressing Keep. **Asked in the testing chat, not a new one**: the method was read with `heron_method` and followed
step by step, so what a fresh chat would ask on its own is NOT measured here; every call and answer is.

| Step | What was seen |
|---|---|
| 1 `REPORT_VIEW_FILTERS`, Level 1 HVAC Duct Plan | *"View 'Level 1 HVAC Duct Plan' (FloorPlan) carries no filters"*, `templateOwned false`, the project's 21 filters each said with the views that use it |
| 2 `REPORT_FILTERABLE_PARAMETERS`, Ducts and Duct Fittings | *System Classification* in `commonParameters`; `unfilterableCategories` none |
| 3 `FILTER_ELEMENTS_BY_CATEGORY` | 540 on the plan - Ducts 258, Duct Fittings 282 |
| 4 `CREATE_VIEW_FILTER perValue=true`, *System Classification*, prefix, the plan | the owner pressed **Keep**; 4 filters, one a value - Exhaust Air 235,60,60 (109 elements in the model), Return Air 147,235,60 (327), Supply Air 60,235,235 (936), Undefined 147,60,235 (294) - each with its rule, count and colour in `readBack`; `alreadyExists` none. **The names read `NR -Supply Air`, not `NR - Supply Air`:** the prefix was sent unquoted and `revit_change` trims a value's end unless it is in double quotes, as its own description says - the session's slip, not the card's |
| 5 `TEST_VIEW_FILTER_MATCH`, *NR -Supply Air* | *"Of 540 tested: 291 MATCH, 249 fail the rule, and 0 are OUT OF SCOPE"* |
| 6 `COPY_VIEW_FILTERS` to Level 2 HVAC Duct Plan, `onlyFilterNamed=` empty | the owner pressed **Keep**; `filtersApplied 4`, `viewsChanged 1`, `blockedByTemplate` none |
| The owner looked | both plans show the ducts in the four colours - his screenshots |

**NR4: PASS**, with the naming slip above.

**NR5, the same sitting** (the testing chat; Ask to Keep ON):

| Part | Result | What was seen |
|---|---|---|
| (a) | **PASS** | NR4's call again: `alreadyExists` the four, *"left exactly as they were, not overwritten"*, nothing made, no box (Revit counted nothing) |
| (b) | **PASS** | the same with `colour=255,0,0`: refused, *"one colour for all of them is refused - leave the colour out; nothing was made"* |
| (c) | **PASS** | *Level 3 HVAC Plan* given the template *Mechanical Plan* through `APPLY_VIEW_TEMPLATE` (kept) - *HVAC Duct Plan* was tried first and holds no filters, `templateOwned false`. Then `templateOwned true` with *"The view template 'Mechanical Plan' owns the filters on 'Level 3 HVAC Plan'"*; `COPY_VIEW_FILTERS` with `onlyFilterNamed=` empty: `blockedByTemplate` *"... governed by template 'Mechanical Plan' - copy onto that template instead"*, `filtersApplied 0`. The lookup did not offer `APPLY_VIEW_TEMPLATE` ([row 5b-1649](../fragment-issues/row-5b-1649.md)) |
| (d) | **Learned, as asked** | `CREATE_VIEW_FILTER` on that plan with prefix *"NR2 - "* made four filters ON it and read their colours back, with no word about the template ([row 5b-1650](../fragment-issues/row-5b-1650.md)). The owner's Ctrl+Z took it back - 25 filters in the project, the plan's five again |
| (e) | **PASS** | `COPY_VIEW_FILTERS` to *Level 1 HVAC Plan* with `onlyFilterNamed` left out: refused before anything was sent - *"'onlyFilterNamed (string)' is a value the CALLER supplies"* |

**NR1, the same sitting** (Revit 2020, session 30228, *P1102 MEP NR*, Ask to Keep ON, the owner pressing Keep).
**Asked in the testing chat, not a new one**, and the plan was NOT arranged as the row says - no ducts tagged by
hand, no pair of tags dragged together: the method was read with `heron_method` `annotate-a-view` and followed
step by step on *Level 1 HVAC Duct Plan* as it stood. The answers were the row's - Ducts and Air Terminals, the
project's default tags, no leader, 2 mm overlap, 2 mm gap. The row gives no `maxPasses` and no tag size; the session
sent `maxPasses=10` and `fallbackTagWidthMm=1200`, `fallbackTagHeightMm=400` (12 by 4 mm on the paper), used only
when every tag has a leader - none had.

| Step | What was seen |
|---|---|
| 1 `FILTER_ELEMENTS_BY_CATEGORY` + `FIND_UNTAGGED_ELEMENTS` | 363 on the plan (*Ducts 258, Air Terminals 105*); `elements 363`, `alreadyTagged 0` - said before anything was tagged |
| 2 `TAG_ELEMENTS_IN_VIEW`, `leader=none` | the owner pressed **Keep**; `tagged 349` (*Duct Tags 244, Air Terminal Tags 105*), `alreadyTagged 0`, `notTagged 0`, `verticalSkipped 14`, `scale 100`; `tagTypesUsed` one line a category, each *"(the project's default)"* |
| 3 `FIND_OVERLAPPING_TAGS`, `minOverlapMm=2` | `pairs 77` - *"185 annotation element(s) compared"* |
| 4 Duct Tags filter (111), `ARRANGE_TAGS` **`minGapMm=200`** - 2 mm times the scale, as the method says | **Keep**; `moved 75`, `stillOverlapping 50`, `bothHadToMove 55`, `gap` 0.656 ft (200 mm) |
| 4 Air Terminal Tags filter (105), the same call | **Keep**; `moved 54`, `stillOverlapping 29`, `bothHadToMove 31` |
| 3 again | `pairs 42`; 40 of them a diffuser tag over a duct tag - two categories, which no call of step 4 compares ([row 5b-1652](../fragment-issues/row-5b-1652.md)) |
| 7 the filter, `FIND_UNTAGGED_ELEMENTS`, `REPORT_TAGS_AND_TARGETS` | *Ducts 557, Air Terminals 105* - not 258 - with the model's element count unchanged; `elements 467`, `alreadyTagged 195`; `tagCount 195`, `orphanTags 0`, `linkedTags 0`. Read twice, the same ([row 5b-1651](../fragment-issues/row-5b-1651.md)) |
| The owner looked | no Temporary Hide/Isolate border; most ducts in his zoomed screenshot carry a tag, some tags still overlap; the whole-plan screenshot too small to count by |

**NR1: FAIL as written** - the second overlap read answers `pairs 42`, not 0. What the row asked the chat to do it
did: the counts said before tagging, `alreadyTagged 0`, one line a tag category, and the gap sent as 200 and said
so. The plan's count changing under it (row 5b-1651) is unexplained. The NR1 entries are left in Revit's undo list,
not undone: NR2 runs on the plan NR1 tagged.

**NR2, the same sitting**, on the plan NR1 tagged, nothing of NR1 undone. By the time it ran, the plan read through
Heron was back to *Ducts 258* (row 5b-1651: it flips).

| Part | Result | What was seen |
|---|---|---|
| (a) | **PASS** | the filter (363) then `FIND_UNTAGGED_ELEMENTS`: `alreadyTagged 349`, `elements 14` - the 14 risers NR1's tag call left bare on purpose (`verticalSkipped`), nothing else |
| After (a), not predicted | **Written down** | `TAG_ELEMENTS_IN_VIEW` with `expect_from` naming (a): `tagged 0`, `verticalSkipped 14`, `notTagged 0`; *"Revit reported nothing added, changed or deleted in the model, so the modeller was not asked"* - no box, no undo entry |
| (b) | **PASS** | the filter again, then the tag call handed the whole set: `tagged 0`, `alreadyTagged 349`, `skipped 349`, `verticalSkipped 14` - no second tag on any duct, no box |
| (c) | **NOT RUN as written** | *P1102 MEP NR* has *M_Flex Duct Tag Round* loaded, so the premise - no Flex Duct tag family - is not met there. The session sent the call without first reading which tag families are loaded: on *Level 2 HVAC Duct Plan* it answered `tagged 54` with *"Flex Duct Tags: M_Flex Duct Tag Round (the project's default)"*, and the owner kept it at the box before reading the ask to Discard; his Ctrl+Z took it back (*Flex Duct Tags: 0* read after). The session's slip, not the card's. Owed: a project without a flex duct tag |
| (d) | **PASS - row 5b-240 seen** | Duct Tags filter (244 this time - NR1 had 111), `ARRANGE_TAGS minGapMm=2`, kept: `moved 91`, `stillOverlapping 54`, `gap` 0.00656 ft - 2 mm in the model, 0.02 mm on the 1:100 sheet: boxes moved until they just clear. The overlap read straight after compared all *349* and answered `pairs 110` - the true count NR1's 42 had been read over part of (row 5b-1651) |

**NR3, the same sitting** - on this plan's duct tags and diffuser tags, not duct and pipe tags: a duct plan carries no
pipe tags; the question the row asks is the same.

| Step | What was seen |
|---|---|
| `FILTER_ELEMENTS_BY_CATEGORY categories=Duct Tags, Air Terminal Tags` | binds: 349 (*Duct Tags 244, Air Terminal Tags 105*) |
| `ARRANGE_TAGS` with `expect_from` naming it, `minGapMm=200`, `maxPasses=10` | takes it; kept; `moved 317` (*Duct Tags 215, Air Terminal Tags 102*), `stillOverlapping 249`, `bothHadToMove 279` - **with one tag size for all**, `halfWidth` 3.27 ft and `halfHeight` 0.67 ft, the duct tag's (row 5b-1652) |
| `FIND_OVERLAPPING_TAGS` | `pairs 34`, over *186* of the 349 tags (row 5b-1651) |

**NR3: Learned, as asked** - a two-category filter binds and `ARRANGE_TAGS` takes it, but it spaces every tag by one
median size, so step 4 should not be told to hand both categories in one call until that is settled (row 5b-1652).

**NR12, the same sitting** (the testing chat, not a new one), *Level 2 HVAC Duct Plan* of *P1102 MEP NR*.

| Step | What was seen |
|---|---|
| The owner turned *Ask to Keep* off | `revit_health`, under Revit 2020 session 30228: *"Ask to Keep is off in this Revit right now: a change made through revit_change is kept at once, with no Keep or Discard box, as one entry in Revit's Undo list"*; his Settings screenshot the same |
| Before the tag call | the chat told the owner the tags would be kept at once, with no box |
| Filter (Ducts, 249) + `FIND_UNTAGGED_ELEMENTS` | `elements 243`, `alreadyTagged 6` |
| `TAG_ELEMENTS_IN_VIEW`, `leader=none` | `outcome: KEPT`, `changed: 223 added (Duct Tags 223)`, `tagged 223`, `verticalSkipped 20`, *"Duct Tags: M_Bottom Elevation Duct Tag ... (the project's default)"*; the answer carries no *"You were asked in Revit"* line. **The owner: no box came.** The plan read 229 duct tags, the model 22,039 elements |
| The owner's one Ctrl+Z | the plan read 6 duct tags again and the model 21,816 - one Undo took every tag. The chat made no second change |
| *Ask to Keep* back on | his screenshot; `revit_health`: *"Ask to Keep is ON in this Revit right now"* |

**NR12: PASS.**

**NR7, the same sitting** - on a host made for it, because *P1102 MEP NR* already holds 89 spaces and 53 zones. The
session made **NR Spaces Host** with `CREATE_FAMILY_DOCUMENT` from Revit 2020's `US Metric\Mechanical-Default_Metric.rte`,
saved straight to `%TEMP%\heron-work\prove-1102\NR Spaces Host.rvt` on the owner's yes, opened it (`ACTIVATE_DOCUMENT`,
`revit_use_this_model`), linked `P1102 ARCH.rvt` origin to origin (`LINK_FILES`, kept), read the link's five levels
(`REPORT_LEVEL_ELEVATIONS includeLinks=true`, a DRAFT read: 0, 3800, 7600, 11400, 12000 mm), made *02 - Floor*, *03 -
Floor* and *Roof* at 3800, 7600 and 11400 (`CREATE_LEVELS`, kept; the template's *Level 2* at 4000 left) and floor plans
for the two new floors (`CREATE_PLAN_VIEW`, kept). The testing chat, not a new one; `heron_method hvac-spaces-and-zones`
read first; Ask to Keep ON, the owner pressing Keep. Midway the owner gave a standing word for this scratch host -
*"whatever you need to test and do for testing you can do it"* - which stood for the yes of steps 5 and the volume switch.

| Step | What was seen |
|---|---|
| 0 `REPORT_OPEN_DOCUMENTS` (DRAFT read) | both projects with a file; *NR Spaces Host* written 2 minutes before |
| 1 `LIST_LINKED_MODELS`, `revit_rooms`, `revit_phases` | *"P1102 ARCH.rvt - loaded, placed 1 time"*; no rooms, no spaces; phases *Existing*, *New Construction* |
| 3 the yes, by name | the chat asked *"May I set the link P1102 ARCH.rvt to Room Bounding ON?"*; the owner: *"Yes, set it"* |
| 3 `SET_LINK_ROOM_BOUNDING linkName=P1102 ARCH.rvt roomBounding=on` | kept; *"P1102 ARCH.rvt: Room Bounding is now ON, read back"*, `changed 1` |
| 4 `SYNC_SPACES_WITH_LINKED_ROOMS updateNames=false`, phase left empty | kept; `created 91`, each line *"room 101 \"Vest.\": space made on Level 1"* and so on - 31 on Level 1, 33 on *02 - Floor*, 27 on *03 - Floor*; `notPlaced 0`, `orphans 0`, **no line says NO AREA** |
| 5 the counts, then `SET_ROOM_LIMITS` level by level, `limitOffset=-300` | 31, 33 and 27 said before; each kept: *"31 set to stop at '02 - Floor' -300 mm, a top at 3500 mm"*, *"33 ... '03 - Floor' ... 7300 mm"*, *"27 ... 'Roof' ... 11100 mm"*; `refused 0`, `topBelowFloor 0` |
| 6 `CREATE_HVAC_ZONE`, one a level | kept; *NR Zone L1* `added 31`, *L2* 33, *L3* 27; `movedFromAnotherZone` read out every time - each space *"LEFT zone 'Default'"*; `refused` holds two lines each time, both information (*"TAKEN OUT of another zone"*, *"AREA reads zero until Revit recomputes it"*), no space turned away |
| 7 `TAG_ELEMENTS_IN_VIEW` on *1 - Mech*, *02 - Floor HVAC Plan*, *03 - Floor HVAC Plan* | kept; `tagged` 31, 33, 27, *"Space Tags: M_Space Tag: Space Tag (the project's default)"*, `notEnclosed 0`, `otherLevel 0` |
| 8 `REPORT_AREA_VOLUME_COMPUTATIONS` | **"Areas and Volumes"** - the template does not start on *Areas only* ([row 5b-1653](../fragment-issues/row-5b-1653.md)); 91 of 91 spaces with a volume |
| 8 `REPORT_ROOM_SPACE_DATA` after a Spaces filter | 91 spaces, each with the architect's number and name, an area and a volume; `unplaced 0`, `unenclosed 0`, `volumeNotComputed 0`. Lobby 102: 3521.8 sq ft (327 m²) and 40441 cu ft (1145 m³) - 3.5 m, the top step 5 set |
| The *Areas only* half, by the card not by hand | `SET_AREA_VOLUME_COMPUTATIONS settings=Volume Computations=Areas only`, kept: *"Volumes now: ... 0 of 91 placed space(s)"*; the read then *"Areas only - Revit computes NO volumes, so a room or space volume reads as not computed"* - the chat said every volume reads nothing because of the setting, not the spaces. Set back to *Areas and Volumes*, kept: 91 of 91 again |
| `revit_rooms` | *"91 MEP space(s) ... 0 unplaced 0 not enclosed"* |

**NR7: PASS**, with row 5b-1653 (the method's sentence about the template, and the row's own premise). NR7's spaces,
zones and tags are left in *NR Spaces Host* for NR10.

**NR10, the same sitting**, on NR7's zones in *NR Spaces Host* (Revit 2020; no Revit 2027 at hand).

| Part | Result | What was seen |
|---|---|---|
| (a) | **PASS** | Vest. 101 and Lobby 102 (both in *NR Zone L1*) from `FILTER_ELEMENTS_BY_ID`, then `CREATE_HVAC_ZONE zoneName=NR10 Moved`, kept: `added 2`, `movedFromAnotherZone` *"Vest. 101 (id 918729) LEFT zone 'NR Zone L1'"* and the same for Lobby 102; Revit's before and after: *"Zone \"NR Zone L1\" -> \"NR10 Moved\""* for each - the first zone lost them. Read through Heron, not the System Browser |
| (b) | **FAIL as written** | Stair 201, then `CREATE_HVAC_ZONE zoneName=NR Zone L2` (taken), kept: `added 1`, *"Stair 201 ... LEFT zone 'NR Zone L2'"* - nothing added to the zone that had the name - but **the new zone carries the same name**: the zones read *Default, NR Zone L1, NR Zone L2, NR Zone L3, NR10 Moved, NR Zone L2*, and `refused` has no line about it - only *"Elements have duplicate \"Name\" values"*, a warning Heron dismissed ([row 5b-1654](../fragment-issues/row-5b-1654.md)) |
| Undo | done | the owner's two Ctrl+Z; the zones read the four of NR7 again |

**NR8, the same sitting.** (a) to (c) on *NR Spaces Host* (NR7's host, its spaces in place - each of the three is
refused before anything is made, so the spaces do not change what it tests); (d) on a second fresh host, **NR Spaces
Host 2**, made the same way as the first (`CREATE_FAMILY_DOCUMENT`, saved to `%TEMP%\heron-work\prove-1102`, ARCH
linked origin to origin, levels at 3800, 7600 and 11400) - the owner's standing word for testing on these hosts.

| Part | Result | What was seen |
|---|---|---|
| (a) | **PASS** | `linkName=No Such Link`: *"No loaded link is named \"No Such Link\", so NOTHING WAS MADE. Loaded: P1102 ARCH.rvt : 1 : location <Not Shared>."* - no box. Its `outcome:` line reads KEPT for a refusal, as row 5b-1635 records |
| (b) | **PASS** | `P1102 STR.rvt` linked as a second Revit link (kept), `linkName` empty: *"2 linked models are loaded - P1102 ARCH.rvt : 1 : location <Not Shared>, P1102 STR.rvt : 2 : location <Not Shared> - and nothing says which holds the rooms, so NOTHING WAS MADE. Name the link."* |
| (c) | **PASS** | the ARCH link copied 100 m east (`COPY_ELEMENTS` on the link instance from `FILTER_ELEMENTS_BY_ID`, kept), `linkName=P1102 ARCH.rvt`: *"2 loaded links answer to \"P1102 ARCH.rvt\" - P1102 ARCH.rvt : 1 : location <Not Shared>, P1102 ARCH.rvt : 3 : location <Not Shared> - so NOTHING WAS MADE. Give the whole name."*; sent again with `"P1102 ARCH.rvt : 1 : location <Not Shared>"` it ran: *"0 space(s) made, 0 renamed, 91 already matching"* |
| (d) | **PASS** | Host 2, the link's Room Bounding read OFF (`SET_LINK_ROOM_BOUNDING roomBounding=off`: *"1 already were"*, no box), then the sync with the name given, kept: `created 91` and a line for each - *"space 918709 reads back with NO AREA - placed where nothing bounds it. Its link may not be Room Bounding in this model"* - 91 of them; Revit's 91 *"Space is not in a properly enclosed region"* warnings dismissed and said. The owner's Ctrl+Z took it back; `revit_rooms` then read no spaces |

**NR9, the same sitting**, on *NR Spaces Host 2* (two phases from the template: *Existing*, *New Construction*; the
link's rooms in its own last phase). The link was made Room Bounding first (`SET_LINK_ROOM_BOUNDING`, kept).

| Step | What was seen |
|---|---|
| `SYNC_SPACES_WITH_LINKED_ROOMS phaseName=Existing`, the first phase | kept; `created 91`, `wantedPhase Existing`, every line *"space made on ..."*, no NO AREA line, no word of the phase |
| The same call again | `alreadyMatching 91`, `created 0` - no box, no undo entry (*"Revit reported nothing added, changed or deleted"*) |
| `revit_rooms` | *"91 MEP space(s) ... 0 unplaced 0 not enclosed"* |
| `READ_ELEMENT_PARAMETERS parameterName=Phase`, three of the spaces | **`New Construction`** each - not the phase asked ([row 5b-1655](../fragment-issues/row-5b-1655.md)) |

**NR9: FAIL** - the second run did answer `alreadyMatching` equal to the rooms, the case the row says would prove row
5b-1589 wrong, but only because the first run put its spaces in the LAST phase, not the first: 5b-1589's own case
was never reached, so it is not corrected here. The owner's Ctrl+Z takes back the first run; the second made nothing.

**NR11, the same sitting**, on *NR Spaces Host 2* with NR9's 91 spaces in place (they read back in the last phase,
row 5b-1655, so they stand for an ordinary first sync). The architect's model was NOT changed in place: the session
copied `P1102 ARCH.rvt` on disk to `P1102 ARCH NR11.rvt`, linked the copy (kept), made it Room Bounding (kept) and read
the baseline - `SYNC_SPACES_WITH_LINKED_ROOMS linkName=P1102 ARCH NR11.rvt`: *"91 already matching"*. The owner unloaded
the link by hand; the session opened the copy (`ACTIVATE_DOCUMENT`, refused while the link was loaded and answered
*"NOT activated"* with no reason), renamed room 101 *Vest.* to *Vestibule* (`SET_PARAMETER_VALUES_BY_ID`, kept, read
back *Vestibule*), deleted room 128 *Storage* (`DELETE_ELEMENTS` after `SELECT_BY_PARAMETER_VALUE` - **the owner pressed
Delete**; its tag went with it) and placed rooms in every enclosed area of the *Roof* level (`PLACE_ROOMS`, kept) -
**four**, not the one the row says - then saved and closed the copy from the host (`SAVE_DOCUMENT closeWindow=true`) and
the owner reloaded the link by hand. The testing chat, not a new one; the owner's standing word for testing stood for
the rename's yes after the chat had asked it by name.

| Step | What was seen |
|---|---|
| First call, `updateNames=false` | kept; *"4 space(s) made, 0 renamed, 89 already matching, 0 room(s) not placed, 1 space(s) with no linked room under them (listed, never deleted)"*; *"room 101 \"Vestibule\": space 918894 reads 101 \"Vest.\" - DIFFERS, left as it is (updateNames is false)"*; four *"room 213 \"Room\": space made on Roof"* lines (213, 215, 236, 237); *"ORPHAN spaces, no linked room under them: 918903"* |
| The chat | read the DIFFERS line out and asked *"May I rename space 101 from \"Vest.\" to \"Vestibule\"?"* before the second call |
| Second call, `updateNames=true` | kept; *"room 101 \"Vestibule\": space 918894 was 101 \"Vest.\", renamed to match"*, `renamed 1`, `created 0`, the orphan listed again |
| `revit_rooms` | *"95 MEP space(s) ... 0 unplaced 0 not enclosed"* - 91 and the four new; no space deleted by either run. *Host 2* holds no zone but Revit's *Default*, so "put in no zone" here means Revit's own default zone |

**NR11: PASS** (four rooms added where the row says one; `created` counted each).

### Ready to run (2026-12-09)

Written by J14 in a cloud session with no Revit - nothing below has run. Every card these methods use is PROVEN
now - `ARRANGE_TAGS` v4, `CREATE_HVAC_ZONE` v2, `SYNC_SPACES_WITH_LINKED_ROOMS` v3, `COLOR_BY_PARAMETER` v2,
`RESET_GRAPHIC_OVERRIDES` v2 - so these are **chat checks of the methods**, not batch jobs. Since the 2026-11-14
runs, rows 5b-240, 5b-1652, 5b-1654, 5b-1589 and 5b-1655 are FIXED in the cards; these runs are what shows it.
Revit 2020, *P1102 MEP NR* (NR1, NR2, NR6), *NR Spaces Host* / *NR Spaces Host 2* (NR9, NR10). **Ask to Keep ON**;
Keep only where the row says, Undo after. Each in a NEW chat.

| # | Type | Look at | Pass | Fail |
|---|---|---|---|---|
| **NR1** | First tag a few ducts by hand and drag two tags on top of each other. Then: *"tag everything in this view for issue"* - answer Ducts and Air Terminals, the project's default tags, no leader, 2 mm overlap, 2 mm gap. Keep each box | The plan, and the chat's steps | `heron_method annotate-a-view` read first; counts of untagged said BEFORE tagging, the hand-tagged in `alreadyTagged`; `tagged` = that count; **one `ARRANGE_TAGS` call for every tag category with `minGapMm=2`** (not 200); the second `FIND_OVERLAPPING_TAGS` answers `pairs 0`; tags about 2 mm apart on the sheet | A gap sent multiplied by the scale; `pairs` above 0 - write the count and which categories |
| **NR2** | (c) only is still owed: in a project with **no Flex Duct tag family loaded** (check Insert > Load Family list first), a plan of flex ducts: *"tag the flex ducts in this view"* | The answer, before any box | Flex ducts in `notTagged`, `notTaggedWhy` saying no tag family for that category is loaded; nothing placed, no box | A tag placed, or a family loaded on its own |
| **NR6** | Override ONE duct by hand (thick red line). *"colour the ducts in this view by system name, pastel"* - Keep. Then *"reset the graphics of the ducts and duct fittings"* - Keep. Then *"reset the graphics of the ducts, fittings, insulation and lining"* - Keep. Undo all | The plan after each; Manage > Filters | `coloured` = ducts + fittings, `wrapsFollowed` the insulation, `legend` one line a system; no new filter. After the first reset the ducts are plain, **the insulation still coloured**, the red duct plain too. After the second the insulation plain. The chat asks a yes before the reset and says both things | A filter added; insulation reset by the first call; no yes asked |
| **NR9** | *NR Spaces Host 2*, two phases, link Room Bounding: *"make the spaces from the architect's link in phase Existing"* - Keep. Same again - Keep. Then *"what phase are these spaces in"* on three of them. Undo both | The answers word for word; Properties > Phase of three spaces | First run's answer names the phase the spaces landed in (the read-back of row 5b-1655's fix); if it is Existing, the second answers `alreadyMatching` = the rooms | Spaces in New Construction without the answer saying so; a second set of spaces made |
| **NR10** | (b) is owed: *NR Spaces Host* after NR7's zones: select one space - *"make a zone called NR Zone L2 with this space"* (a name already taken). Keep, look at the System Browser, Undo. Revit 2027 at hand: NR10 (a) there too | System Browser > Zones | Refused before anything is made: no zone, `added 0`, no space moved, `refused` names the zone that has the name. On 2027: no zone, a plain sentence that the release has no call for it - write it down | A second zone of the same name |
