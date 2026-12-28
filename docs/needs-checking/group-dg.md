# Needs checking — Group DG

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-10-12 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group DG - every tag on an old element made again on the element that replaced it, in every view (2026-10-12)

**Tracked as GitHub issue [#984](https://github.com/Ajmalpshaik/Heron-AI/issues/984) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

On 2026-10-12, on Revit 2020, three in-place split AC outdoor units in project 4355-BHVD-3D-60P00-BL006A
were replaced by a loadable family. The old units carried 16 tags of *TCM_TG_HVAC Equipment: Equipment
Tag* across 9 floor plans and sections, all with leaders, and no Heron tool could move them: no Revit
release lets a tag be pointed at another element. [FRAGMENT-ISSUES row 5b-442](../fragment-issues/section-5b-rows-426-450.md).

**What was built - a new capability, after `TAG_ELEMENTS` was weighed and kept apart.**
`COPY_TAGS_TO_REPLACEMENTS` (FRG-VIEW-121) reads a CSV of old id, new id; takes the new elements from a
filter or the selection; finds every tag in the model by what it points at; and makes each one again on
the new element - same view, same type, head, leader, end condition, free end, elbow, orientation and
(2022 on) rotation - reading each back and naming per view what did not hold. It never deletes an old
tag: deleting the old element does that, on the owner's yes.

**Measured without Revit, 2026-10-12.** The tag members it uses were read off `RevitAPI.xml` for all
eight releases (the 2022 split is looked up by name at run time). It compiles on all eight
(`tools/check-fragments-compile.py`), and "copy the tags from the old units to the new units" reaches it
by identity on Revit 2020. **Nothing below has run in Revit.** The arrangement is in
[`copy-tags-to-replacements-2026-10-12.yaml`](../../tools/jobs/copy-tags-to-replacements-2026-10-12.yaml),
read by `batch-prove --dry-run` as 1 WOULD RUN.

**What the code assumes and only Revit can say** - each is reported in the answer rather than refused:
that `IndependentTag.Create` by type works for an equipment tag on Revit 2020, or that the by-category
fallback plus `ChangeTypeId` does; that an elbow written on an ATTACHED leader holds (FRG-VIEW-088
measured that it may not - the end is never freed to force it); that a free end and a head written
after creation stay where they were put; and that a view's collector says whether the new element is
seen there.

Never on 4355-BHVD-3D-60P00-BL006A or any working project. With `HERON_CLIENT_ID=heron-pc`,
`--session <process id>` when two Revits are connected, and `< /dev/null` on every line.

**Matched to the recorded proof, 2026-12-03 (D1, a cloud session, no Revit; issue [#984](https://github.com/Ajmalpshaik/Heron-AI/issues/984)).** `copy-tags-to-replacements` is PROVEN at version 1 (signed by Ajmal PS 2026-10-22, commit b35d224a; C# unchanged): Heron Capture Test, Revit 2020, session 60544, both legs rolled back. Each item was read against that record; nothing was run again. DG8 was struck earlier (the signature). **DG2 is the closest match** - its negative is the recorded negative to the word - and stays owed because the recorded positive had no section view and no free leader end. Every other item is still owed, and each says what the proof did not cover.

| # | Run | Look for |
|---|---|---|
| **DG1** | Arrange on **Revit 2020**: a new project from the Mechanical template, saved as **Heron Copy Tags Test**; three Mechanical Equipment instances A, B, C on Level 1; A tagged with an equipment tag in the Level 1 plan (leader, end Attached, an elbow dragged in), again in the same plan with a FREE leader end, and in a section through A with no leader; B and C untagged. The two CSVs in `%TEMP%\heron-work\copy-tags\` with the ids read off Manage > IDs of Selection | `pairs-positive.csv` is `Old,New` then `<A>,<B>`; `pairs-negative.csv` is `Old,New` then `<C>,<B>` **Proof read 2026-12-03 (D1, a cloud session, no Revit) - still owed.** An arrangement, not a result. The signed proof arranged its own on Heron Capture Test (21,317 elements, Revit 2020, session 60544): 7 pairs from a selection of 105. No A, B and C test project was built as this row says. Nothing to strike until DG2 to DG7 run on it. |
| **DG2** | `python tools/batch-prove.py tools/jobs/copy-tags-to-replacements-2026-10-12.yaml`, PROJECT-TITLE filled | positive: `made` 3 - two in the plan, one in the section. negative (C, no tags anywhere): `made` 0, `madeTags` empty, `oldWithNoTags` naming C, and `report` saying C has no tag on it anywhere so nothing was made. Look at the views afterwards - B untagged: rollback has failed on this PC before (BD1) **Proof read 2026-12-03 (D1, a cloud session, no Revit) - still owed; the issue lists it as already settled - it is the closest match in the group, but not exact.** copy-tags-to-replacements is PROVEN at version 1 (signed by Ajmal PS 2026-10-22, commit b35d224a; C# unchanged): Heron Capture Test, Revit 2020, both legs rolled back as Revit reported. Positive: 7 pairs, `made 8` across two plans (Level 1 HVAC Plan 4 of 4, North Level 1 HVAC Plan 4 of 4), `notReproduced 0`. Negative: `made 0`, `madeTags` empty, `oldWithNoTags` naming both old ids, the report saying each has no tag on it anywhere in the model - this row's negative to the word. Not matched: this row's positive is `made 3` with one tag in a section and one with a free leader end, and neither a section nor a free end was in the recorded run. A PROVEN card reads ALREADY under `batch-prove`, so run the legs by name. |
| **DG3** | By hand through `revit_change`, DG2's positive kept | each new tag on B: Properties shows A's tag type; its head on A's tag's head; Leader on in the plan and off in the section; the free one's end on the same point; **record whether the attached elbow held** - `report` names it if not. A's three tags still there **Proof read 2026-12-03 (D1, a cloud session, no Revit) - still owed.** The signed proof's positive was rolled back, so no tag was kept and no Properties page, head, leader or elbow was looked at on screen; its record says only `notReproduced 0` after the read-back. The kept run is not on record. |
| **DG4** | The same `revit_change` again, straight after | `made` 0 and `alreadyThere` naming all three of A's tags - nothing doubled **Proof read 2026-12-03 (D1, a cloud session, no Revit) - still owed.** The proof ran each leg once (`alreadyThere 0` on its positive). No second run straight after is on record. |
| **DG5** | The refusals: undo DG3 with one Ctrl+Z, hide B in the section (Hide in View > Elements) and run the positive again; a CSV line `<A>,<A>`; a pair whose new id is a duct not handed in | the section tag in `notCopied` (`refused` before version 2) with "not seen in this view"; `badRows` 1; `rowsUnmatched` 1; nothing made for them **Proof read 2026-12-03 (D1, a cloud session, no Revit) - still owed.** The proof's legs read `refused 0`, `badRows 0` and `rowsUnmatched 0`; none of the three refusals was asked. |
| **DG6** | The second route: delete A on the test copy | A's tags go with it; the tags on B stay, in every view **Proof read 2026-12-03 (D1, a cloud session, no Revit) - still owed.** Not run: the card's `second_route` reads NOT ESTABLISHED, and the card was signed (DG8) without this row, on the owner's word. |
| **DG7** | DG2 and DG3 on **Revit 2024** and **2027**, the arrangement made again from that release's template | the same answers, and on 2024 a tag with a rotation angle keeps it. Compiled on all eight releases; what Revit DOES was measured on none **Proof read 2026-12-03 (D1, a cloud session, no Revit) - still owed.** The card carries one proof, Revit 2020. Nothing is recorded on 2024 or 2027. |
| ~~**DG8**~~ | The signature, on the owner's word only, after DG2, DG3 and DG6 | `python brain/heron_validate.py accept copy-tags-to-replacements --by "Ajmal PS"` **STRUCK 2026-12-03 (R2, a cloud session, no Revit) - the sign step is done: copy-tags-to-replacements is PROVEN at version 1, signed by Ajmal PS on 2026-10-22 (Revit 2020), positive and negative on the card - DG2, DG3 and DG6 stay as their rows say; nothing was run again** |

### Ready to run (2026-12-09)

*Written by J8 in a cloud session with no Revit. Nothing here was run; nothing is struck.* Never on 4355-BHVD-3D-60P00-BL006A or any working project. Set `HERON_CLIENT_ID=heron-pc`. For the chat lines, **Ask to Keep ON**.

- **DG1 - your hands, Revit 2020.** Build **Heron Copy Tags Test** as the DG1 row says (A, B, C; A's three tags). Then write the two CSVs in `%TEMP%\heron-work\copy-tags\`. OWNER: fill in A's, B's and C's ids from Manage > IDs of Selection. **Pass:** the plan and the section show A's three tags, and B and C have none.
- **DG2 - command line, Revit 2020.** The card is PROVEN on 2020, so batch-prove reads it ALREADY. Run the two legs by name: `python mcp/client/heron_bridge_client.py validate --in "Heron Copy Tags Test" --write --setup filter-elements-by-category --keep-chain --set csvPath=C:/Users/ajmal/AppData/Local/Temp/heron-work/copy-tags/pairs-positive.csv --negative-set csvPath=C:/Users/ajmal/AppData/Local/Temp/heron-work/copy-tags/pairs-negative.csv --setup-set "category=Mechanical Equipment" --setup-set "levelId=Level 1" --negative-setup-set "category=Mechanical Equipment" --negative-setup-set "levelId=Level 1" copy-tags-to-replacements`. **Pass:** the positive `made` 3 (two in the plan, one in the section); the negative `made` 0 with `oldWithNoTags` naming C; B untagged afterwards. **Fail:** any other count, or B left with a tag.
- **DG3 - chat, KEEP.** Select A and B and type *"copy the tags from the old unit to the new unit"*, giving `pairs-positive.csv`. Press **Keep**. **Look at** each new tag on B: Properties type the same as A's; Leader on in the plan and off in the section; the free end on the same point. Note whether the attached elbow held. **Pass:** all of those hold, and A's three tags are still there. **Fail:** a missing tag, the wrong type, or a leader that changed.
- **DG4 - chat, straight after DG3.** Type the same sentence again. **Pass:** `made` 0, with all three of A's tags in `alreadyThere`. **Fail:** any new tag (doubled).
- **DG5 - chat, Discard each.** Undo DG3 with one Ctrl+Z. Hide B in the section and run DG3's sentence again. Then use a CSV line `<A>,<A>`, then a pair whose new id is a duct that was not handed in. **Pass:** in turn, the section tag in `notCopied`, `refused` before version 2 ("not seen in this view"), `badRows` 1 and `rowsUnmatched` 1, with nothing made. **Fail:** a tag made for any of them.
- **DG6 - your eyes, the second route.** On the copy with DG3 kept, delete A. **Pass:** A's tags go with it, and B's tags stay in every view. **Fail:** a tag on B gone.
- **DG7 - a job file, Revit 2024 then 2027.** `python tools/batch-prove.py tools/jobs/j8-dg-copy-tags-revit2024-2027-2026-12-09.yaml --release 2024 --dry-run`, then the real run; later the same with `--release 2027`. First make DG1 again in that release and write that model's ids into the CSVs. **Pass:** `PASS` with DG2's numbers. On 2024, a rotated tag keeps its angle.
