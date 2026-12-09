# Needs checking — Group AY

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-09-27 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group AY - `offset-tags-from-host`: every tag moved a set paper distance off its own element (2026-09-27)

**Tracked as GitHub issue [#984](https://github.com/Ajmalpshaik/Heron-AI/issues/984) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**One fragment from one sitting on 2026-09-27, in "heron ai bulding" on Revit 2024, and it is DRAFT.**
[`offset-tags-from-host`](../../brain/fragments/offset-tags-from-host/fragment.yaml) -
OFFSET_TAGS_FROM_HOST, FRG-VIEW-113 - moves each tag handed in to so many paper millimetres right and up of
ITS OWN element, and switches its leader on (end attached), off, or leaves it. Air terminal, duct, pipe,
equipment, door and window tags, and room, space and area tags; which tags, how far and the leader are all
values. It compiles on every release from 2020 to 2027. It has run in a chat on the owner's working model,
and **a chat run is not a proof**: no fingerprint was taken and nothing was rolled back
([D-30](../DECISIONS.md)), so no row below is closed by it.

**Why it exists.** On FloorPlan "Level 1 - Air Terminal Layout" (1:75, sheet M-104) the 90 air terminal tags
sat on top of their diffusers after the tag family was edited. Every tag fragment in the library decides the
position by its own rule - spread apart, stacked, one point for all, room centre - and none takes a distance
from each tag's own element. The owner asked for it general: *"when you are creating something it should be
useful for the next thing also"*.

**The working run, 2026-09-27 - a chat run, not a proof.** "heron ai bulding", Revit 2024, Heron session
46596, Changes on. Each call was `revit_change` SELECT_BY_CATEGORY_NAME `categoryName=Air Terminal Tags`,
`inViewOnly=FloorPlan: Level 1 - Air Terminal Layout` (90 found), then OFFSET_TAGS_FROM_HOST with
`expect_from` naming it, `offsetRightMm=8`, `offsetUpMm=6`, `addLeader=true`:

1. `tagCategories=Duct Tags` - the negative. `moved` 0, `otherCategory` 90, nothing else in any list.
   M-104's viewport box centre (311.78, 303.18) mm before and after.
2. `tagCategories=Air Terminal Tags` - `moved` 90, `leadersOn` 90, every head read back within 0 mm of its
   target on paper, `fromBoxCentre` 0, nothing refused. M-104 (311.78, 303.18) mm before and after -
   **it did not move**, so the put-back was not needed. **Kept.**
3. The same again - `moved` 0, `alreadyThere` 90, `leadersOn` 90, M-104 (311.78, 303.18) mm. This is the
   read-back: the target is measured from each diffuser, so a second run finds every tag there.

Then `revit_read` REPORT_TAGS_AND_TARGETS on the same 90: `tagCount` 90, `tagTargets` 90, `orphanTags` 0,
`multiTags` 0 - every tag still points at one element. **The viewport did not shift in any of the three
runs**, although two earlier tag changes in this view moved it 30 and 43 mm the same day; what moved it then
is not known, and the put-back branch has never run on a model (AY3).

**Changed after that run, on the pull request's review (2026-09-28).** The run above was on the code before
this change. The 2020/2021 split no longer uses a version `#if` - the add-in compiles fragments with no
release symbols, so the `#if` always took the 2022-and-later branch ([row 5b-181](../FRAGMENT-ISSUES.md#)) -
and each member is looked up on the tag at run time instead. A tag whose head reads back off target is now
put back as it was, not only one Revit refuses; a kept free leader end is read back and named in
`leaderNotAsAsked` if it travelled; a viewport is put back only when its box is the same size before and
after; `report` and `viewportKept` are accounting, so the negative is judged on `moved` and `leadersOn`;
and the job file gives the negative's chain its own values ([row 5b-242](../FRAGMENT-ISSUES.md#)). **The
changed code has run once, changing nothing** - same model and session, 2026-09-28, after another chat had
switched the 90 leaders off: SELECT_BY_CATEGORY_NAME then OFFSET_TAGS_FROM_HOST 8 and 6 mm, `addLeader=keep`,
gave `moved` 0, `alreadyThere` 90, `noHostLocation` 0 - every diffuser found through the run-time lookup -
`leadersOn` 0 and M-104 at (311.78, 303.18) mm before and after. Nothing else in the changed code has run on a
model; AY1 is its first real test.

Every row runs on a TEST COPY of "heron ai bulding" - never the working model.

**Matched to the recorded proof, 2026-12-03 (D1, a cloud session, no Revit; issue [#984](https://github.com/Ajmalpshaik/Heron-AI/issues/984)).** `offset-tags-from-host` is PROVEN at version 2 (signed by Ajmal PS 2026-10-18, commit 73408ddf; its C# unchanged since 2026-10-15): Project1, Revit 2020, session 2648, both legs rolled back - one tag moved 500 mm, and the negative handed a tag in with `tagCategories=Room Tags`. Each item below was read against that record and against what the group's own text says was run; nothing was run again. **Nothing is struck:** the proof ran none of this group's cases (no leader, no Revit 2024, not 90 tags, no second route). The issue lists AY1 as already settled; it is not, and the row says why. The earlier mark on AY3 (*re-run on the merged card*) is withdrawn: only the way the tags are picked changed, the card under test did not.

| # | Check | Expected |
|---|---|---|
| **AY1** | The two legs ([D-30](../DECISIONS.md)) - **a draft, not yet signed.** With `HERON_CLIENT_ID=heron-pc` set and the test copy in front, `python tools/batch-prove.py tools/jobs/offset-tags-from-host-heron-ai-bulding-2026-09-27.yaml --dry-run`, then the same without `--dry-run`. The positive asks for 10 and 4 mm, not the 8 and 6 the copy already has, so every tag has to move. **Do not sign yet** - the draft's `second_route` reads NOT ESTABLISHED until AY2 is done | `PASS`. The positive: `moved` 90, `leadersOn` 90, `report` saying every head within 0 mm. The negative - `tagCategories=Duct Tags` on the same 90: `moved` 0, `otherCategory` 90. `viewportKept` the same before and after on both legs. Afterwards the tags are back at 8 and 6 - both legs are rolled back **Proof read 2026-12-03 (D1, a cloud session, no Revit) - still owed; the issue lists it as already settled, and it is not.** The card is PROVEN at version 2 (signed by Ajmal PS, commit 73408ddf; its C# is unchanged since 2026-10-15): Project1 (3,047 elements), Revit 2020, session 2648, both legs rolled back. Positive: `moved 1`, 500 mm right and 0 up, `addLeader=keep`, every head within 0 mm. Negative: the same view's tag handed in with `tagCategories=Room Tags`, `moved 0`, `otherCategory 1`. That is a D-30 pair, but not this row's: not Revit 2024, not the 90 air terminal tags, no leader asked (`leadersOn 0`, this row wants 90), not 10 and 4 mm, and the negative was Room Tags, not Duct Tags. The 2026-09-27 chat run above was kept on the working model and is not a proof. A PROVEN card reads ALREADY under `batch-prove`, so run the two legs by name through the bridge client. |
| **AY2** | The second route, THEN the signature. On the WORKING model after the chat run: pick three diffuser tags on the plan and read Leader (checked) and Leader End Condition (Attached) in Properties, and measure one head from its diffuser with Revit's Measure tool on the sheet. Write what was seen into the `second_route` field of the draft `brain/proof-drafts/` holds for `offset-tags-from-host`. Only then `python brain/heron_validate.py accept offset-tags-from-host --by "Ajmal PS"` and set `heron-status: PROVEN` | Leader on, end Attached, and the head 8 mm right and 6 mm up of the diffuser on paper - **read on screen, not inferred from `moved`** **Proof read 2026-12-03 (D1, a cloud session, no Revit) - still owed; the signature half is done, the reading is not.** The card was signed PROVEN at version 2 (Ajmal PS, 2026-10-18, commit 73408ddf) with its `second_route` still reading NOT ESTABLISHED - so it was signed without this row, which asked for the reading first. No Leader, End Condition or Measure-tool reading of three diffuser tags is written anywhere, and the card's `second_route` is not filled in. This row is the open second route. |
| **AY3** | The viewport put-back. On a test copy, turn M-104's view Crop Region OFF, then in a chat run SELECT_BY_CATEGORY_NAME and OFFSET_TAGS_FROM_HOST with `offsetRightMm=60` so the tags reach past the plan's edge and the box has to grow | `viewportKept` saying the box CHANGED SIZE and was NOT put back, with both sizes - and on the sheet, the plan itself where it was. A "PUT BACK" line here is a failure: recentring a box that grew moves the plan by half the growth **Proof read 2026-12-03 (D1, a cloud session, no Revit) - still owed; the card has not moved.** An earlier mark here (R2) said to re-run on the merged card because select-by-category-name was merged into filter-elements-by-category (DEPRECATED 2026-11-01). That only changes how the tags are picked: the card under test, offset-tags-from-host, is PROVEN at version 2 and unchanged, so the case runs as written with the tags picked by filter-elements-by-category and set-selection. The signed proof's positive (Project1, Revit 2020, 500 mm right, rolled back) did print the NOT-put-back line with both sizes - box 529.87 x 529.93 mm to 827.09 x 529.93 mm, centre (422.5, 296) to (571.11, 296) mm on A101 - but the Crop Region is not recorded as off, and nobody looked at the sheet to see the plan stayed where it was, which is the pass. A PUT BACK line is still a failure. |
| **AY4** | Other tag kinds, one chat run each on a test copy: duct tags (`addLeader=keep`, measured from the duct's middle), door tags, and room tags (`tagCategories=Room Tags`, `addLeader=true`) | Each moved, `fromBoxCentre` 0, nothing in `notSupported`; the room tags' leaders on and their end still inside the room - **a room tag has no end condition**, so `leaderNotAsAsked` stays empty **Proof read 2026-12-03 (D1, a cloud session, no Revit) - still owed.** The signed proof (see AY1) moved one tag on Revit 2020 with `fromBoxCentre 0` and `notSupported 0`, but its record does not name the tag category it moved (its negative's arrangement picks the view's Door Tags), so even the door tags are not struck. No duct tags with `addLeader=keep` and no room tags with `addLeader=true` ran, so nothing says a room tag's leader end stays inside the room. |

**Written back 2026-11-12, read in a cloud container (no Revit) - nothing was run here.** Since this group was
written: `OFFSET_TAGS_FROM_HOST` reads PROVEN on its card, at version 2 - its `proof` block is signed by Ajmal PS,
2026-10-18, on Project1 (3,047 elements), Revit 2020, session 2648. So where this page calls a card named here DRAFT,
or says nothing has run in Revit, that was true when it was written and is out of date as a statement about the card.
Whether AY1 to AY4 were what that proof ran is NOT sorted here: for the owner.

### Ready to run (2026-12-09)

*Written by J8 in a cloud session with no Revit. Nothing here was run; nothing is struck.* On a **test copy** of "heron ai bulding" in Revit 2024. For the chat lines, **Ask to Keep ON**; press **Discard** unless the line says Keep.

- **AY1 - a job file.** `python tools/batch-prove.py tools/jobs/j8-ay-offset-tags-revit2024-2026-12-09.yaml --release 2024 --dry-run`, then the same with `--session <pid>` and no `--dry-run`. The card is PROVEN on Revit 2020, so this is its Revit 2024 entry (D-131). The older job file is refused: it picks the tags with the retired select-by-category-name. **Pass:** `PASS`, with the positive `moved` 90 and `leadersOn` 90, and the negative `otherCategory` 90 and `moved` 0. **Fail:** any other verdict, or the tags not back at 8 and 6 mm afterwards.
- **AY2 - your eyes, on the working model, no chat.** Pick three diffuser tags on "Level 1 - Air Terminal Layout" and read Leader and Leader End Condition in Properties. Then use Measure on the sheet to measure one head from its diffuser. **Pass:** Leader checked, end Attached, the head 8 mm right and 6 mm up on paper. **Fail:** anything else. Write what you saw on the AY2 row (the card's `second_route`).
- **AY3 - chat, Discard.** On the test copy, turn M-104's view Crop Region OFF, open the plan and type: *"move the air terminal tags in this view 60 mm right of their diffusers"*. **Look at** the `viewportKept` line, then at M-104. **Pass:** the box CHANGED SIZE and was NOT put back (both sizes named), and the plan has not moved on the sheet. **Fail:** a "PUT BACK" line, or the plan moved.
- **AY4 - chat, Discard each.** Type *"move the duct tags in this view 8 mm right and 6 mm up of their ducts, keep the leaders as they are"*, then *"... the door tags ..."*, then *"move the room tags 8 mm right and 6 mm up of their rooms with a leader"*. **Pass:** each one moved, `fromBoxCentre` 0 and `notSupported` empty, and the room tags' leaders on with their ends inside the room (`leaderNotAsAsked` empty). **Fail:** a tag in `notSupported`, or a room tag leader ending outside its room.
