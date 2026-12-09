# Needs checking — Group KI

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone. **The
> register's rules, and every group's place in it, are on that page.** A new row for this group goes in
> this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads it back
> into the register for every tool that reads it, so a row here is seen exactly as it was seen there.

## Group KI - material tags and multi-category tags: `TAG_MATERIAL_OR_MULTI_CATEGORY` (2026-11-01)

**Tracked as GitHub issue [#984](https://github.com/Ajmalpshaik/Heron-AI/issues/984) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

Asked for in the modeller's words: *"add material tags to these walls"*, *"tag the materials of this
floor"*, *"multi-category tag these elements"*, *"tag these with the multi-category tag"* - Revit's
Annotate > Material Tag and Multi-Category Tag. Nothing in Heron placed either on purpose.
`brain/heron_retrieve.py` on each sentence, Revit 2024, offered `TAG_ELEMENTS_IN_VIEW`, `TAG_ROOMS` and
`COPY_TAGS_TO_REPLACEMENTS` first.

| What | Where | What it does |
|---|---|---|
| `TAG_MATERIAL_OR_MULTI_CATEGORY` (MODIFY) | [`brain/fragments/tag-material-or-multi-category`](../../brain/fragments/tag-material-or-multi-category/fragment.yaml) | Places one material tag or one multi-category tag on each element handed in, in one plan, section, elevation, detail view or locked 3D view, of the tag type the modeller **names** - a Material Tags type makes material tags, a Multi-Category Tags type multi-category tags. Any other view is refused by name. **No tag type named, or one neither kind has: nothing is placed** and both kinds' loaded types are listed; a wall tag or room tag type is named with its own category. An element already carrying **that kind** of tag in the view is left and named - a wall tag does not stop a material tag. Rooms, spaces and areas, types and annotation, elements with no material (for a material tag) and elements with no location are named with the reason. Every tag is read back - its kind, type and element - and a wrong one removed inside the same undo |

**Why a new card and not a widening.** `TAG_ELEMENTS` would hand a multi-category tag type to the same
Revit call, but it is PROVEN and any change under its `impl/` would make its proof stale; it skips an
element carrying *any* tag, never checks the kind of tag type, and lists nothing when none is named.
**Why one card for both kinds:** the same call, the same inputs and the same answer, with the tag type
deciding which - as `TAG_ROOMS` carries rooms, spaces and zones. No neighbouring card was edited.

**What is done and what is not.** It compiles for all eight releases, 2020 to 2027
(`tools/check-fragments-compile.py`, 2026-11-01, a Linux container). Read off the shipped assemblies of
all eight with `tools/api-surface --members`: both `IndependentTag.Create` overloads, `IsMaterialTag`,
`IsMulticategoryTag`, `TagText`, `Element.GetMaterialIds(bool)`, `Options.ComputeReferences`,
`Face.MaterialElementId`, `View3D.IsLocked`, `OST_MaterialTags` and `OST_MultiCategoryTags` are present
and unchanged 2020-2027. What a tag points at splits at 2022 (`TaggedLocalElementId` before,
`GetTaggedLocalElementIds` after) and is read by name, as `TAG_ROOMS` does. **Nothing here has run in
Revit.** The card is DRAFT.

**Not known from the assemblies, and recorded here rather than guessed** (KI2 and KI3 measure them):
whether Revit takes a **material tag on the element** itself or only on a **face** of it - the card tries
the element first, then the faces drawn in the view, largest first, and counts the face ones in
`findings`; **which layer's material** a material tag on a compound wall reads; whether
`IndependentTag.Create` honours a material or multi-category tag type passed to it -
`TAG_ELEMENTS_IN_VIEW` measured it giving the default type instead, so the card sets the type again and
reads it back; and whether a dependent view shares these tags with its primary.

**Routing.** Checked through `heron_retrieve.find` on two scratch stores, before and after the card, over
every declared utterance and routing-table sentence: no declared utterance moved. One routing-table
sentence moved between two cards its table does not name - *"draw a curtain wall"*, claimed by
`CREATE_WALL` and not reached since 2026-09-24, from `REPORT_CURTAIN_ELEMENTS` to
`REPORT_CURTAIN_WALL_TYPE`, both reads. Declaring it was weighed in row 5b-387 and left to the owner, so it
is not declared here. Three sentences **nobody declares** - *"tag the walls"*, *"tag these walls"* (from
`TAG_ELEMENTS_IN_VIEW`) and *"tag the floors"* (from `TAG_ROOMS`) - now reach this card, pulled by the
modeller's own *"... these walls"* and *"... this floor"*; a wall tag type named here is refused and
nothing placed. Recorded on the card for the owner; no words were declared elsewhere to win them back.

**The model - the Project2 scratch model in Revit 2020**, never saved, as built on 2026-10-18: five
Generic - 200mm walls on Level 1 with a partition, two rooms and one floor
([`revit2020-scratch-round1-2026-10-18.yaml`](../../tools/jobs/revit2020-scratch-round1-2026-10-18.yaml)
lists it). Every run rolled back except KI5's one run. The job file is
[`tools/jobs/tag-material-or-multi-category-ki-2026-11-01.yaml`](../../tools/jobs/tag-material-or-multi-category-ki-2026-11-01.yaml)
(`--dry-run` reads it back and sends nothing). Every line below with `HERON_CLIENT_ID=heron-pc`,
`--session <process id>` when two Revits are connected, and `< /dev/null`.

**Matched to the recorded proof, 2026-12-03 (D1, a cloud session, no Revit; issue [#984](https://github.com/Ajmalpshaik/Heron-AI/issues/984)).** `tag-material-or-multi-category` is PROVEN at version 1 (signed by Ajmal PS 2026-11-13, commit ccb8b063; C# unchanged since 2026-11-04): P1102 MEP, Revit 2020, session 41776 - ten ducts given a multi-category tag, and an unknown tag type refused. **No material tag type was loaded in that model, so material tags never ran.** Each item was read against that record; nothing was run again and nothing is struck.

| # | Run | Look for |
|---|---|---|
| **KI0** | *Open.* The Project2 scratch model open and in front in Revit 2020, **nothing selected**, Changes on at the ribbon. If no Multi-Category Tags family is loaded, load one (Insert > Load Family, Annotations) | The title bar reads Project2 **Proof read 2026-12-03 (D1, a cloud session, no Revit) - still owed.** A set-up on the Project2 scratch model. The signed proof ran on P1102 MEP, where *no material tag type is loaded* (`typesLoaded`: Material tag types: none loaded) - so a material tag cannot be run there until one is loaded. |
| **KI1** | *Read the types - also the "none named" negative.* `tag-material-or-multi-category` with `--write`, `view` FloorPlan: Level 1, `tagType` left out, the walls of Level 1 from `filter-elements-by-category` | `tagged` 0, *No tag type was named, and one is never chosen for you*, `typesLoaded` listing the material and the multi-category tag types. Write the material one into the job file, both legs **Proof read 2026-12-03 (D1, a cloud session, no Revit) - still owed.** tag-material-or-multi-category is PROVEN at version 1 (signed by Ajmal PS 2026-11-13, commit ccb8b063; C# unchanged since 2026-11-04): P1102 MEP (21,457 elements), Revit 2020, session 41776, both legs rolled back, in *Callout of Level 1 HVAC WSHP TYP*. Both legs printed `typesLoaded`. The none-named case never ran: the proof's negative named a tag type that does not exist (*No material or multi-category tag type is called 'Zz No Such Tag'*). |
| **KI2** | *Material tags: the D-30 positive, and its negative - THE NEGATIVE FIRST.* The job file | Negative: the rooms of Level 1 - `tagged` 0, every room in `notTaggable`, *a room, space or area, which takes its own kind of tag*. Positive: one material tag per wall, *<n> material tag(s) placed in "Level 1"*. **Record** the *taken by Revit on a face* count and what each tag reads in *The tags read* **Proof read 2026-12-03 (D1, a cloud session, no Revit) - still owed.** tag-material-or-multi-category is PROVEN at version 1 (signed by Ajmal PS 2026-11-13, commit ccb8b063; C# unchanged since 2026-11-04): P1102 MEP (21,457 elements), Revit 2020, session 41776, both legs rolled back, in *Callout of Level 1 HVAC WSHP TYP*. No material tag ran at all (none loaded), and this row's negative (rooms handed in, `notTaggable`) did not either. |
| **KI3** | *Multi-category tags.* KI2 again with the multi-category tag type KI1 listed, both legs | Negative: as KI2. Positive: one multi-category tag per wall, *<n> multi-category tag(s) placed*; any wall Revit refused named in `notPlaced` with Revit's words **Proof read 2026-12-03 (D1, a cloud session, no Revit) - still owed.** tag-material-or-multi-category is PROVEN at version 1 (signed by Ajmal PS 2026-11-13, commit ccb8b063; C# unchanged since 2026-11-04): P1102 MEP (21,457 elements), Revit 2020, session 41776, both legs rolled back, in *Callout of Level 1 HVAC WSHP TYP*. Positive, multi-category: `tagged 10` - 10 ducts, one multi-category tag each, type M_Multi Category Tag, `notPlaced` empty, *The tags read: Ducts Mitered Elbows / Taps: "(blank)"...* - this row's positive on Revit 2020, with ducts and not walls. Not run: this row's negative (rooms, `notTaggable`); the proof's negative was an unknown tag type, which is a different refusal. |
| **KI4** | *The refusals.* KI2's positive with `tagType` a Wall Tags type the model has; then with `view` the wall schedule | First: refused naming the type and *(Wall Tags), not a material or multi-category tag type*. Second: refused naming the view. Nothing placed either time **Proof read 2026-12-03 (D1, a cloud session, no Revit) - still owed.** tag-material-or-multi-category is PROVEN at version 1 (signed by Ajmal PS 2026-11-13, commit ccb8b063; C# unchanged since 2026-11-04): P1102 MEP (21,457 elements), Revit 2020, session 41776, both legs rolled back, in *Callout of Level 1 HVAC WSHP TYP*. Neither refusal ran (a Wall Tags type; a schedule as the view). The proof's negative was an unknown tag type. |
| **KI5** | *Kept, through `try-once`, on the modeller's yes.* KI2's positive on a saved copy, FloorPlan: Level 1 in front | Keep or Discard. Then the same run again tags nothing - every wall in `alreadyTaggedHere` - and Select All Instances > Visible in View on one new tag counts `tagged`: the second route **Proof read 2026-12-03 (D1, a cloud session, no Revit) - still owed.** The signed legs were rolled back; nothing was kept, so no second run read `alreadyTaggedHere` and no Select All Instances count was made. |
| **KI6** | *Revit 2024 or later.* KI2 and KI3 again | The same answers - and on 2022 or later the reading of what a tag points at goes the other way **Proof read 2026-12-03 (D1, a cloud session, no Revit) - still owed.** The card carries one proof, Revit 2020. Nothing ran on Revit 2024. |

### Ready to run (2026-12-09)

*Written by J8 in a cloud session with no Revit. Nothing here was run; nothing is struck.* Use the Project2 scratch model, never a working model. Set `HERON_CLIENT_ID=heron-pc`. For the chat lines, **Ask to Keep ON**; press **Discard** unless the line says Keep.

- **KI0 - your hands, Revit 2020.** Open Project2 with nothing selected. Load a Multi-Category Tag family, and a Material Tag family if none is loaded (Insert > Load Family > Annotations).
- **KI1 - chat.** In FloorPlan: Level 1 type *"add material tags to the walls of Level 1 in this view"* and give no tag type. **Pass:** `tagged` 0, *"No tag type was named..."*, and `typesLoaded` listing material and multi-category types. OWNER: write the material tag type it lists into both `tagType` lines of `tools/jobs/tag-material-or-multi-category-ki-2026-11-01.yaml`, replacing the guess `Material Name`.
- **KI2 - command line, Revit 2020.** The card is PROVEN on 2020, so batch-prove reads it ALREADY. Run it by name: `python mcp/client/heron_bridge_client.py validate --in Project2 --write --setup filter-elements-by-category --keep-chain --set "tagType=<KI1's material type>" --set "view=FloorPlan: Level 1" --negative-set "tagType=<KI1's material type>" --negative-set "view=FloorPlan: Level 1" --setup-set category=Walls --setup-set "levelId=Level 1" --negative-setup-set category=Rooms --negative-setup-set "levelId=Level 1" tag-material-or-multi-category`. **Pass:** the negative gives `tagged` 0 with every room in `notTaggable`; the positive gives one material tag per wall. Record the *"taken by Revit on a face"* count. **Fail:** a tag on a room, or none on the walls.
- **KI3 - command line.** The same line with the multi-category type KI1 listed in both `tagType` values. **Pass:** the negative as KI2; the positive one multi-category tag per wall, with any refused wall in `notPlaced` in Revit's words.
- **KI4 - chat, Discard each.** Type *"add material tags to these walls with &lt;a Wall Tags type the model has&gt;"*, then the same naming the wall schedule as the view. **Pass:** the first refused *"(Wall Tags), not a material or multi-category tag type"*, the second refused naming the view, and nothing placed.
- **KI5 - chat, KEEP, on a saved copy.** Type KI2's sentence with the material type and press **Keep**. Type it again, then use Select All Instances > Visible in View on one new tag. **Pass:** the second run gives every wall in `alreadyTaggedHere`, and the count equals `tagged`.
- **KI6 - a job file, Revit 2024.** Open a 2024 copy of Project2 (opened and saved in 2024). Run `python tools/batch-prove.py tools/jobs/tag-material-or-multi-category-ki-2026-11-01.yaml --release 2024 --dry-run`, then the real run with `--session <pid>`, after KI1's type is written in. **Pass:** `PASS` with KI2's answers. Run KI3's line by name on the same copy.
