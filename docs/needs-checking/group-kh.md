# Needs checking — Group KH

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone. **The
> register's rules, and every group's place in it, are on that page.** A new row for this group goes in
> this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads it back
> into the register for every tool that reads it, so a row here is seen exactly as it was seen there.

## Group KH - area tags in an area plan: `TAG_AREAS` (2026-11-01)

**Tracked as GitHub issue [#984](https://github.com/Ajmalpshaik/Heron-AI/issues/984) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

Asked for in the modeller's words: *"tag all the areas in this area plan"*, *"put area tags on these
areas"* - Revit's Annotate > Area Tag. Nothing in Heron placed an area tag. `brain/heron_retrieve.py` on
both sentences, Revit 2024, offered `PLACE_AREAS` first, then `CREATE_AREA_PLAN`, `TAG_ROOMS` and
`REPORT_AREAS`.

| What | Where | What it does |
|---|---|---|
| `TAG_AREAS` (MODIFY) | [`brain/fragments/tag-areas`](../../brain/fragments/tag-areas/fragment.yaml) | Places one area tag on each area handed in - the selection, or `FILTER_ELEMENTS_BY_CATEGORY` with Areas and the plan's level - in **one area plan**, of the area tag type the modeller **names**. Any other view is refused by name, nothing placed. **No tag type named, or one no area tag type has: nothing is placed** and the loaded area tag types are listed; a room tag type is named with its own category. Named and left, each with its reason: not an area, another area scheme, another level, already tagged in this plan, not placed, not enclosed, refused by Revit. Every tag is read back - its type and its area - and a wrong one removed inside the same undo |

**Why a new card and not a widening.** `TAG_ROOMS` is PROVEN, so any change under its `impl/` would make
its proof stale; it was not edited. And an area tag needs an area plan of the area's own scheme, where
a room tag needs a floor plan - the view rule, the scheme rule and the creation call all differ.

**What is done and what is not.** It compiles for all eight releases, 2020 to 2027
(`tools/check-fragments-compile.py`, 2026-11-01, a Linux container). Read off the shipped assemblies of
all eight with `tools/api-surface --members`: `Creation.Document.NewAreaTag(ViewPlan, Area, UV)`,
`AreaTag.Area`, `ViewPlan.AreaScheme`, `Area.AreaScheme` and `BuiltInCategory.OST_AreaTags` are present
and unchanged 2020-2027. **Nothing here has run in Revit.** The card is DRAFT.

**Not known from the assemblies, and recorded here rather than guessed** (KH3 and KH4 measure them):
whether `NewAreaTag` makes the project's default area tag type or the last one used - the card sets the
named type either way and reads it back; whether a dependent view of an area plan shares its area tags
with its primary, as `TAG_ROOMS` believes of room tags; and whether an area tag placed at an area's own
point lands inside it.

**Routing.** Checked through `heron_retrieve.find` on two scratch stores, before and after the card, over
every declared utterance and routing-table sentence: none changed the card it reaches. Two questions
nobody declares - *"which areas are not tagged"*, *"are all the areas tagged"* - moved from
`FIND_UNTAGGED_ELEMENTS` (a read) to this card, which writes. That read cannot see area tags either.
Recorded on the card, as `TAG_ROOMS` records the same for rooms; not repaired by declaring words nobody
said.

**The model - the Project2 scratch model in Revit 2020**, never saved, where `CREATE_AREA_PLAN`,
`PLACE_AREAS` and `REPORT_AREAS` were proved on 2026-10-18. Every run below is rolled back except KH1's
arrangement and KH5's one run. The job file is
[`tools/jobs/tag-areas-kh-2026-11-01.yaml`](../../tools/jobs/tag-areas-kh-2026-11-01.yaml) (`--dry-run`
reads it back and sends nothing). Every line below with `HERON_CLIENT_ID=heron-pc`,
`--session <process id>` when two Revits are connected, and `< /dev/null`.

**Matched to the recorded proof, 2026-12-03 (D1, a cloud session, no Revit; issue [#984](https://github.com/Ajmalpshaik/Heron-AI/issues/984)).** `tag-areas` is PROVEN at version 1 (signed by Ajmal PS 2026-11-16, commit 06068f9c; C# unchanged since 2026-11-04): night-scratch, Revit 2024, session 8292, both legs rolled back - a Heron Area Plan, one area tagged, and a room tag type refused. This group asks Revit 2020 on Project2, with two areas. Each item was read against that record; nothing was run again and nothing is struck. KH4's second case, and KH3's and KH6's positive, are answered on Revit 2024; the rest did not run.

| # | Run | Look for |
|---|---|---|
| **KH0** | *Open.* The Project2 scratch model open and in front in Revit 2020, **nothing selected**, Changes on at the ribbon | The title bar reads Project2 **Proof read 2026-12-03 (D1, a cloud session, no Revit) - still owed.** A set-up on Revit 2020's Project2. The signed proof ran on Revit 2024. |
| **KH1** | *Arrange, and KEEP it.* By hand, or with `create-area-plan`, `create-area-boundary-lines` and `place-areas` kept: a Gross Building area plan of Level 1 called **Heron Area Plan**, boundary lines on the outside of the walls, and two areas A1 and A2 in it, with **no area tag** - Revit's own Area tool tags each area as it is placed unless *Tag on Placement* is off, so delete any it made | Project Browser > Area Plans (Gross Building) shows Heron Area Plan; the plan shows A1 and A2 and no area tag **Proof read 2026-12-03 (D1, a cloud session, no Revit) - still owed.** A set-up, and two of the tools it names are gone: create-area-boundary-lines was merged into create-room-separation-lines and place-areas into place-rooms (both DEPRECATED 2026-11-01). The signed proof's arrangement used create-area-plan, create-room-separation-lines and place-rooms on night-scratch; "by hand" still works as written. |
| **KH2** | *Read the types - also the "none named" negative.* `tag-areas` with `--write`, `view` Heron Area Plan, `tagType` left out, the areas of Level 1 from `filter-elements-by-category` | `tagged` 0, *No area tag type was named, and one is never chosen for you*, `typesLoaded` listing the area tag types. Write the one to use into the job file, both legs **Proof read 2026-12-03 (D1, a cloud session, no Revit) - still owed.** tag-areas is PROVEN at version 1 (signed by Ajmal PS 2026-11-16, commit 06068f9c; C# unchanged since 2026-11-04): night-scratch (3,203 elements), Revit 2024, session 8292, both legs rolled back. The none-named case never ran: the proof's positive named M_Area Tag and its negative named a room tag type. Both legs did print `typesLoaded` (*Area tag types: 'M_Area Tag: M_Area Tag'*). |
| **KH3** | *The D-30 positive, and its negative - THE NEGATIVE FIRST.* The job file | Negative: the walls of Level 1 - `tagged` 0, every wall in `notAreas`. Positive: `tagged` 2, `newTags` 2 ids, *2 area tag(s) placed in "Heron Area Plan" (Gross Building)*. **Record** whether either new tag needed its type changed **Proof read 2026-12-03 (D1, a cloud session, no Revit) - still owed.** tag-areas is PROVEN at version 1 (signed by Ajmal PS 2026-11-16, commit 06068f9c; C# unchanged since 2026-11-04): night-scratch (3,203 elements), Revit 2024, session 8292, both legs rolled back. Positive: `tagged 1`, `newTags` 1, *1 area tag(s) placed in "Heron Area Plan" (Gross Building)* - this row's positive on Revit 2024, one area instead of two. Not run: this row's negative (the level's walls handed in, every wall in `notAreas`) - the proof's negative was a room tag type, which is KH4's second case - and Revit 2020. Whether a new tag needed its type changed is not recorded. |
| **KH4** | *The refusals.* KH3's positive with `view` Level 1 (a floor plan); then with `tagType` a room tag type the model has | First: refused *"Level 1" is a FloorPlan view, not an area plan*, nothing placed. Second: refused naming the room tag type and its category, nothing placed **Proof read 2026-12-03 (D1, a cloud session, no Revit) - still owed.** tag-areas is PROVEN at version 1 (signed by Ajmal PS 2026-11-16, commit 06068f9c; C# unchanged since 2026-11-04): night-scratch (3,203 elements), Revit 2024, session 8292, both legs rolled back. The second case is matched: the proof's negative was `tagType=Room Tag`, refused *'Room Tag' is 'M_Room Tag: Room Tag' (Room Tags), not an area tag type... Nothing was placed.*, `tagged 0`. The first case (a floor plan as the view, *is a FloorPlan view, not an area plan*) never ran. |
| **KH5** | *Kept, through `try-once`, on the modeller's yes.* KH3's positive on a saved copy, Heron Area Plan in front | Keep or Discard. Then the same run again tags nothing - both areas in `alreadyTaggedHere` - and Revit's own Select All Instances > Visible in View on one new tag counts 2: the second route **Proof read 2026-12-03 (D1, a cloud session, no Revit) - still owed.** The signed legs were rolled back; nothing was kept, so no second run read `alreadyTaggedHere` and no Select All Instances count was made. |
| **KH6** | *Revit 2024 or later.* KH3 again | The same answers. Nothing the card calls changed between releases **Proof read 2026-12-03 (D1, a cloud session, no Revit) - still owed.** tag-areas is PROVEN at version 1 (signed by Ajmal PS 2026-11-16, commit 06068f9c; C# unchanged since 2026-11-04): night-scratch (3,203 elements), Revit 2024, session 8292, both legs rolled back. Its positive answers the positive half of KH3 on Revit 2024; KH3's negative did not run, and this row says KH3 again. |

### Ready to run (2026-12-09)

*Written by J8 in a cloud session with no Revit. Nothing here was run; nothing is struck.* Use the Project2 scratch model, never a working model. Set `HERON_CLIENT_ID=heron-pc`. For the chat lines, **Ask to Keep ON**; press **Discard** unless the line says Keep.

- **KH0, KH1 - your hands, Revit 2020.** Open Project2 with nothing selected. Make **Heron Area Plan** (Gross Building, Level 1) with areas A1 and A2 and no area tag, as KH1 says, and keep it. **Pass:** the Project Browser shows the plan, and the plan shows A1 and A2 untagged.
- **KH2 - chat.** In Heron Area Plan type *"tag the areas in this area plan"* and give no tag type. **Pass:** `tagged` 0, *"No area tag type was named..."*, and `typesLoaded` listing the area tag types. OWNER: if the type is not called `Area Tag`, change both `tagType` lines in `tools/jobs/tag-areas-kh-2026-11-01.yaml` to the name listed before KH3.
- **KH3 - a job file, Revit 2020.** `python tools/batch-prove.py tools/jobs/tag-areas-kh-2026-11-01.yaml --release 2020 --dry-run`, then the real run with `--session <pid>`. The card is PROVEN on 2024, so this is its 2020 entry. **Pass:** the negative (walls) gives `tagged` 0 with every wall in `notAreas`; the positive gives `tagged` 2 and `newTags` 2. **Fail:** a tag placed on a wall, or `POSITIVE EMPTY`.
- **KH4 - chat, Discard.** Open "Level 1" (a floor plan) and type *"tag the areas of Level 1 with &lt;KH2's type&gt; in this view"*. **Pass:** refused, *"Level 1" is a FloorPlan view, not an area plan*, nothing placed. (The room-tag-type half is already on the proof.)
- **KH5 - chat, KEEP, on a saved copy.** In Heron Area Plan type *"tag the areas in this area plan with &lt;KH2's type&gt;"*. Press **Keep**. Type it again. Then select one new tag and use Select All Instances > Visible in View. **Pass:** the second run tags nothing, with both areas in `alreadyTaggedHere`, and the count is 2.
- **KH6 - command line, Revit 2024.** The card is PROVEN on 2024 already, so run KH3 by name on a 2024 copy of the same arrangement: `python mcp/client/heron_bridge_client.py validate --write --setup filter-elements-by-category --keep-chain --set "tagType=<KH2's type>" --set "view=Heron Area Plan" --negative-set "tagType=<KH2's type>" --negative-set "view=Heron Area Plan" --setup-set category=Areas --setup-set "levelId=Level 1" --negative-setup-set category=Walls --negative-setup-set "levelId=Level 1" tag-areas`, with the model in front. **Pass:** the same answers as KH3.
