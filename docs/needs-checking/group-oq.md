# Needs checking — Group OQ

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone. **The
> register's rules, and every group's place in it, are on that page.** A new row for this group goes in
> this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads it back
> into the register for every tool that reads it, so a row here is seen exactly as it was seen there.

## Group OQ - seven tools changed on the owner's answers of 2026-11-19/20: tag gaps on paper, the dashboard's subcategories, a link's settings, reloading with no undo, spaces with no area, Object Styles' material, revision numbers that do not move - DRAFT until proved (2026-11-20)

**Tracked as GitHub issue [#907](https://github.com/Ajmalpshaik/Heron-AI/issues/907) since 2026-11-20** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Written back 2026-12-27, read on the card files - nothing was run in Revit.** Today: `arrange-tags`
PROVEN, version 4; `report-model-dashboard` DRAFT, version 6; `list-linked-models` DRAFT, version 4;
`reload-links` DRAFT, version 3; `sync-spaces-with-linked-rooms` PROVEN, version 3; `list-categories`
PROVEN, version 4; `edit-revision-numbering-sequence` PROVEN, version 3. Where this page gives a card named
here another status or version, that was true when it was written. No check is struck by this: a card's
proof is one recorded run, and each row asks its own.

**Matched to the recorded proofs, 2026-12-03 (session R4, a cloud session with no Revit; issue #907).** Struck: none. Re-run on the card's current version: OQ1, OQ2 (`arrange-tags` v4), OQ3, OQ4 (`report-model-dashboard` v5), OQ5, OQ6 (`list-linked-models` v3), OQ9, OQ10 (`sync-spaces-with-linked-rooms` v3). Still owed: OQ7, OQ8, OQ11 - OQ14. Five of the seven cards were signed PROVEN on the night runs of 2026-11-24 and 2026-11-26, but each proof ran a general case, not the case its version was raised for (below). Each item below was read against the proof block on its card as `main` holds it; nothing was run again and nothing was signed. An item is struck only where a recorded run on a named model ran its own case, positive and negative, on the release it asks.

**Why:** on 2026-11-19 and 2026-11-20 the owner, Ajmal PS, answered decision rows on
[#924](https://github.com/Ajmalpshaik/Heron-AI/issues/924), [#921](https://github.com/Ajmalpshaik/Heron-AI/issues/921) and
[#926](https://github.com/Ajmalpshaik/Heron-AI/issues/926), with his standing word that a real defect in a
PROVEN tool is fixed even though the tool goes back to DRAFT. Each tool below was changed in its C#, its
version raised, and set to DRAFT; each PROVEN card keeps its old proof block as the record of what it proved.

| Tool | Was | Now | Row | Checks |
|---|---|---|---|---|
| [`arrange-tags`](../../brain/fragments/arrange-tags/fragment.yaml) (`ARRANGE_TAGS`) | PROVEN v2 | DRAFT v3 | [5b-240](../fragment-issues/section-5b-rows-226-250.md) | OQ1, OQ2 |
| [`report-model-dashboard`](../../brain/fragments/report-model-dashboard/fragment.yaml) (`REPORT_MODEL_DASHBOARD`) | PROVEN v3 | DRAFT v4 | [5b-1355](../fragment-issues/section-5b-rows-1351-1375.md) | OQ3, OQ4 |
| [`list-linked-models`](../../brain/fragments/list-linked-models/fragment.yaml) (`LIST_LINKED_MODELS`) | PROVEN v1 | DRAFT v2 | [5b-474](../fragment-issues/section-5b-rows-451-475.md) | OQ5, OQ6 |
| [`reload-links`](../../brain/fragments/reload-links/fragment.yaml) (`RELOAD_LINKS`) | DRAFT v2 | DRAFT v3 | [73](../fragment-issues/section-5-rows-051-075.md) | OQ7, OQ8 |
| [`sync-spaces-with-linked-rooms`](../../brain/fragments/sync-spaces-with-linked-rooms/fragment.yaml) (`SYNC_SPACES_WITH_LINKED_ROOMS`) | PROVEN v1 | DRAFT v2 | [5b-1125](../fragment-issues/section-5b-rows-1101-1125.md) | OQ9, OQ10 |
| [`list-categories`](../../brain/fragments/list-categories/fragment.yaml) (`LIST_CATEGORIES`) | PROVEN v3 | DRAFT v4 | [5b-1427](../fragment-issues/section-5b-rows-1426-1450.md) | OQ11, OQ12 |
| [`edit-revision-numbering-sequence`](../../brain/fragments/edit-revision-numbering-sequence/fragment.yaml) (`EDIT_REVISION_NUMBERING_SEQUENCE`) | PROVEN v2 | DRAFT v3 | [5b-414](../fragment-issues/section-5b-rows-401-425.md) | OQ13, OQ14 |

**What changed, in one line each:**

- **`ARRANGE_TAGS` v3** - `minGapMm`, `fallbackTagWidthMm` and `fallbackTagHeightMm` are PAPER millimetres,
  multiplied by the view's scale, as `STACK_TAGS` takes its gap. A size measured off a leaderless tag is not
  multiplied. [`annotate-a-view`](../../brain/skills/annotate-a-view.yaml) now sends the paper figure as given;
  it told the chat to multiply it first, which would now scale it twice. Group NR's NR1 and NR2 (d) were
  corrected to match.
- **`REPORT_MODEL_DASHBOARD` v4** - a `categories` row whose category has a parent (a subcategory) is named
  with the parent beside it - *"Center line (Ducts)"* - and carries `parent` and its first 5 element ids in
  `sampleIds`; the findings line counts categories by the one each row belongs to, and names the
  subcategories apart. `brain/heron_model_dashboard.py` counts the same way. `elementTotal` and `instances`
  keep their rule.
- **`LIST_LINKED_MODELS` v2** - each link FILE: path type (Relative, Absolute, Server), saved path, Room
  Bounding, Overlay or Attachment, nested or not, unloaded for this user only or not; each PLACEMENT:
  pinned, workset, and its name as Revit shows it (which ends with its shared position). A new `summary`
  string carries every line whole. Every member it reads is on 2020 to 2027 (`tools/api-surface`, 2026-11-20).
  **While it is DRAFT, Heron's starter checklist** (`brain/heron_checklists.py` `STARTER`, whose checks are
  PROVEN reads) **checks** *every linked file is loaded* **with `REPORT_EXTERNAL_REFERENCES`' `unloaded`**
  instead of its `notLoaded`; put it back once OQ5 and OQ6 pass.
- **`RELOAD_LINKS` v3** - when anything was done, the FIRST finding reads *"No undo: Revit's Undo and Discard
  cannot take this back."*; the card says to ask first, every time, on a real model, and that it is proved
  on a scratch copy of a sample model only.
- **`SYNC_SPACES_WITH_LINKED_ROOMS` v2** - a space made that reads back with no area leaves `created` and is
  counted in a new `noArea`, its line saying whether the link's type is Room Bounding. Version 1 counted
  it as made. A space is still made only where the linked model has a placed room.
- **`LIST_CATEGORIES` v4** - every Object Styles row ends with two more columns: the Material (`-` on an
  annotation row, `none` where none is set) and the category's kind (Model, Annotation, Analytical). The
  first five columns are unchanged.
- **`EDIT_REVISION_NUMBERING_SEQUENCE` v3** - a settings change is refused only when an ISSUED revision's
  printed number would really change: each one's number as Revit prints it now is placed in the numbering
  and printed again under the settings asked for. The same is allowed and said; a different one refused
  with both numbers; one that cannot be worked out (numbering per SHEET above all) refused as before.

**Read off the code and the shipped assemblies, NOT run in Revit:** each compiles for every release it
claims (`tools/check-fragments-compile.py` 2020, 2022, 2024, 2025 and 2027, 2026-11-20, a cloud container
with the .NET 10 SDK) and every Revit member it names is on 2020 to 2027 (`tools/check-api-surface.py`, the
same day). **Nothing here has run in Revit.** Owed a real Revit: what `Category.Parent` names for the
Snowdon *Center line* elements (row 5b-1355 never read one); whether `RevitLinkType.PathType`,
`AttachmentType` and the link type's `WALL_ATTR_ROOM_BOUNDING` read what Manage Links and Type Properties
show; whether Revit permits a RELOAD inside the transaction `revit_change` opens (row 73 measured only the
unload); whether linked walls bound a host space inside a group that is KEPT (row 5b-1125); that
`Category.Material` is the Material Object Styles shows; and that `Revision.RevisionNumber` is what a
sheet's revision schedule prints under per-project numbering.

**The models, every row: scratch copies, never a working model.** Copy
`Snowdon Towers Sample HVAC.rvt` (Revit 2024 or later, its six links beside it) to
`%TEMP%\heron-work\oq\oq-snowdon.rvt` for OQ3, OQ5 and OQ7; a new project from the default template,
saved as `%TEMP%\heron-work\oq\oq-blank.rvt`, for OQ4, OQ6, OQ11, OQ13 and OQ14; a scratch Generic
Annotation family for OQ12; and for OQ9 and OQ10 a scratch MEP project with **only** an architect's
sample model linked into it (origin to origin), saved as `oq-mep.rvt` beside its link `oq-arch.rvt`. Open
the copy in a Revit with no working model in front, or save and close the working model first. **OQ7 and
OQ8 change a link outside Revit's undo: run them on `oq-snowdon.rvt` only, and only after the owner has
said yes for that run** - row 73, his answer of 2026-11-20. Read the document name on every reply.

| ID | Do this | Pass looks like |
|---|---|---|
| **OQ1** | *`ARRANGE_TAGS` v3 positive, rolled back.* On `oq-blank.rvt`, a floor plan at **1:100**: two doors, each with a leaderless door tag, the two tags dragged on top of each other. `FILTER_ELEMENTS_BY_CATEGORY` *Door Tags* in that plan, then `ARRANGE_TAGS` with `expect_from` naming it, `minGapMm=2`, `maxPasses=10`, `fallbackTagWidthMm=12`, `fallbackTagHeightMm=4`. Press **Keep**; measure the gap on the plan; Undo | `moved` 1 or 2, `stillOverlapping` empty, `measuredFrom` 2, and in the run record `gap` **0.656 ft** (2 mm x 100 = 200 mm). The two tag boxes about 2 mm apart at 1:100. Version 2 gave `gap` 0.00656 ft - boxes touching **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #907) - RE-RUN ON THE CARD'S CURRENT VERSION.** `arrange-tags` is **PROVEN at version 4** (signed 2026-11-26, *Night Rig 1126*, **Revit 2020**, session 50628): 6 Duct Size tags with `minGapMm` 3, `moved 2`, `stillOverlapping 0`, and the run record's `gap` 0.984 ft - 3 mm of paper x the view's scale - rolled back. That shows the paper-millimetre scaling this item is about, but not this item's case: two door tags at 1:100, `minGapMm=2`, `gap` 0.656 ft, Keep, and the gap measured on the plan. |
| **OQ2** | *`ARRANGE_TAGS` v3 negative - nothing clashes.* The same plan with the two door tags apart, each in clear space; the same call | `moved 0`, `stillOverlapping` empty, `notTags` empty - nothing was moved. Then once with `minGapMm=200` on the OQ1 pair: `gap` **65.6 ft** in the record - a figure scaled by the caller is scaled again; write `moved` down and Undo **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #907) - RE-RUN ON THE CARD'S CURRENT VERSION.** Version 4's negative was `minGapMm=0`, `moved 0`. Not run: two tags already apart, and `minGapMm=200` scaled twice (`gap` 65.6 ft). |
| **OQ3** | *`REPORT_MODEL_DASHBOARD` v4 positive.* `oq-snowdon.rvt`, its links loaded. `revit_read REPORT_MODEL_DASHBOARD` | Every row of `categories` that JT1 read as *"Center line"* is now named with its parent beside it - *"Center line (Ducts)"* or whatever the parent is - with `parent` set and up to 5 `sampleIds`; every other row `parent` null. `elementTotal` still the sum of every row's `instances` (JT1's 4750 on that copy, give or take what the copy holds). The findings line counts those rows as subcategories, not categories. **Then select one `sampleIds` id in Revit (Select by ID) and read its category in Properties - write it down: row 5b-1355 never knew what these elements are** **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #907) - RE-RUN ON THE CARD'S CURRENT VERSION.** `report-model-dashboard` is **PROVEN at version 5** (signed 2026-11-24, *Night Rig 1124*, **Revit 2024**, session 26904, read-only). Not read: a subcategory's parent on Snowdon's *Center line* rows, `sampleIds`, and the category of one such id in Properties. |
| **OQ4** | *`REPORT_MODEL_DASHBOARD` v4 - a by-eye check of the sub-category naming, not an empty D-30 leg: on `oq-blank` its one wall is counted in `elementTotal`, the card's one result (row 5b-1969).* `oq-blank.rvt` holding one wall and no model line (a model line's line style is a subcategory of Lines) | Every row `parent` null; no `sampleIds` key anywhere; the findings line's category count equal to the rows, and no *"subcategor"* in it **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #907) - RE-RUN ON THE CARD'S CURRENT VERSION.** Version 5's negative was a family, *M_Desk*. Not run: `oq-blank` with one wall and no model line, `parent` null on every row. |
| **OQ5** | *`LIST_LINKED_MODELS` v2 positive.* `oq-snowdon.rvt`. First read, by hand: Manage Links (Reference, Path Type, Saved Path) for every link; one link type's Room Bounding in Type Properties; one placement's Pinned and Workset in Properties. Then `revit_read LIST_LINKED_MODELS` | `summary` names all six files, each with the path type, saved path, Room Bounding, Overlay or Attachment and nested that Revit shows; each placement pinned or NOT pinned and its workset as Properties shows; no setting reads NOT READ on a loaded link. `findings` one line a file. `elements` six placements, `notLoaded` empty **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #907) - RE-RUN ON THE CARD'S CURRENT VERSION.** `list-linked-models` is **PROVEN at version 3** (signed 2026-11-26, *Night Rig 1126* with a link *Night Link Source.rvt* **not loaded**, **Revit 2020**, session 50628). Not run: Snowdon's six loaded links on Revit 2024 against Manage Links by hand - path type, saved path, Room Bounding, pinned, workset. |
| **OQ6** | *`LIST_LINKED_MODELS` v2 negative.* `oq-blank.rvt`, no link | `summary` EMPTY, `elements` empty, `notLoaded` empty. **And on `oq-snowdon.rvt` after OQ5**, with one link type's Room Bounding turned off by hand: that file reads *"Room Bounding: no"*, the others as OQ5 read them, and Manage Links exactly as before - the read changed nothing **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #907) - RE-RUN ON THE CARD'S CURRENT VERSION.** Version 3's negative is this item's first leg in kind - a document with no link, `summary` empty, `elements` 0 - but it ran on a family (*Night Tag*) on Revit 2020, not `oq-blank`. The second leg (Room Bounding turned off by hand on Snowdon) did not run. |
| **OQ7** | *`RELOAD_LINKS` v3 positive - SCRATCH COPY ONLY, the owner's yes first.* `oq-snowdon.rvt`: one link placement selected, `revit_change RELOAD_LINKS unload=false` | Whatever Revit does inside the transaction `revit_change` opens, written down - **the first thing to find out** (row 73 measured only the unload: refused inside, done outside). If it reloads: the FIRST finding reads *"No undo: Revit's Undo and Discard cannot take this back."*, then Revit's raw result code; Manage Links reads Loaded; and Discard (or Undo) leaves the reload in place - write down which **NO LONGER OWED, 2026-12-03 - withdrawn, not passed: [D-221](../decisions/D-221.md), accepted by the owner, keeps a link's reload his own click on Manage Links, so no tool runs it and this check has nothing to run.** Earlier note: **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #907) - still owed.** `reload-links` is still DRAFT at version 3 with only its 2026-09-14 proof of version 2 (Snowdon, Revit 2024). Scratch copy only, and the owner's yes first (row 73). Nothing recorded. **Seen 2026-12-03 night, for the record only (Revit 2024 build 24.3.60.12, Heron session 14440, add-in 0.4.0.0 built from main 0e055742, the owner's laptop; Snowdon Towers, in memory; rolled back):** a rolled-back `RELOAD_LINKS unload=false` on the model's 6 links reloaded none - each *"FAILED: Operation is not permitted"*, `done` 0. Revit 2024 refuses `Reload()` inside Heron's group as 2020 does (row 5b-2072), which is what D-221 settled. Nothing changed in the model. |
| **OQ8** | *`RELOAD_LINKS` v3 negative - SCRATCH COPY ONLY.* On `oq-snowdon.rvt` unload one link by hand in Manage Links, then `revit_change RELOAD_LINKS unload=true` with that link selected | `done 0`, its type id in `alreadyUnloaded`, *"was ALREADY unloaded - nothing was done to it"*, and **no** *"No undo"* line - nothing was changed. Reload it by hand afterwards **NO LONGER OWED, 2026-12-03 - withdrawn, not passed: [D-221](../decisions/D-221.md), as OQ7.** Earlier note: **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #907) - still owed.** Same card, same state. Nothing recorded. |
| **OQ9** | *`SYNC_SPACES_WITH_LINKED_ROOMS` v2 positive, KEPT.* `oq-mep.rvt`: `oq-arch.rvt`'s link type Room Bounding ON (Type Properties, by hand), no spaces yet. `revit_change SYNC_SPACES_WITH_LINKED_ROOMS linkName=oq-arch phaseName= updateNames=false`; press **Keep**; read Revit's Space schedule | `created` one per placed room in the link, `noArea` EMPTY, no line saying NO AREA; every space in the schedule with an area and its room's number and name. **If a space reads NO AREA here - link bounding and the change kept - that is the finding row 5b-1125 waited for:** write down its id and its line. Undo **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #907) - RE-RUN ON THE CARD'S CURRENT VERSION.** `sync-spaces-with-linked-rooms` is DRAFT at **version 3** (row 5b-1655, after this item was written for version 2), with only its 2026-10-18 proof of version 1. Run it on version 3. |
| **OQ10** | *`SYNC_SPACES_WITH_LINKED_ROOMS` v2 negative.* The same, with the link type's Room Bounding **OFF** and no walls in `oq-mep.rvt` | `created` EMPTY; `noArea` one space per placed room, each line *"NO AREA ... NOT counted as made; its link is NOT Room Bounding in this model"*; the summary line naming them apart. Version 1 gave `created 2` on Project1 for two such spaces and judged PASS. Discard **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #907) - RE-RUN ON THE CARD'S CURRENT VERSION.** Same card, DRAFT version 3. Run it on version 3. |
| **OQ11** | *`LIST_CATEGORIES` v4 positive.* `oq-blank.rvt`: Manage > Object Styles, Generic Models given a material (write its name down). `revit_read LIST_CATEGORIES categories="Generic Models"` | The Generic Models row ends *"\| <that material> \| Model"*; each subcategory row under it ends with its own material or *none*, and *Model*; the first five columns as Object Styles shows them **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #907) - still owed.** `list-categories` is PROVEN at version 4 (signed 2026-11-24, *Night Rig 1124*, **Revit 2024**), the version this item was written for, but by tracking three inputs (*Walls* 15 rows, *Doors* 12, *Furniture* 4) - not *Generic Models* with a material set by hand. |
| **OQ12** | *`LIST_CATEGORIES` v4 negative.* In the scratch Generic Annotation family, `categories="Generic Annotations"`; and on `oq-blank.rvt`, `categories="Doors"` with no material set for Doors | Every Generic Annotations row's material `-` and kind *Annotation*, no material name on any; the Doors row's material *none* **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #907) - still owed.** Not run: *Generic Annotations* in a family, and *Doors* with no material set (the proof tracked *Doors* by its row count, 12, only). |
| **OQ13** | *`EDIT_REVISION_NUMBERING_SEQUENCE` v3 positive, rolled back.* `oq-blank.rvt`, revisions numbered **per project**: an alphanumeric numbering whose custom list is `AA, BB, CC, D, E`; four revisions on it, the first three **Issued**; read a sheet's revision schedule (AA, BB, CC, D). `revit_change EDIT_REVISION_NUMBERING_SEQUENCE` with that numbering's name (on 2020 or 2021 `name=Alphanumeric`) and `customSequence=AA, BB, CC, DD, EE`; press **Keep**, read the schedule, Undo | `changed` names the list change and says the issued revisions print exactly what they printed before - AA, BB, CC; the schedule reads AA, BB, CC, **DD**. Version 2 refused it. If the schedule shows AA to CC differently, `RevisionNumber` is not what the sheet prints - that is the finding **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #907) - still owed.** `edit-revision-numbering-sequence` is PROVEN at version 3 (signed 2026-11-24, *Night Rig 1124*, **Revit 2024**) - positive a custom list changed *A..Z* to *AA, BB, CC, DD, EE* with the numbering *used by no revision*. This item's case, issued revisions that print the same, was not run. |
| **OQ14** | *`EDIT_REVISION_NUMBERING_SEQUENCE` v3 negative.* The OQ13 model as it was, the fourth revision **Issued** too: `customSequence=AA, BB, CC, DD, EE`. Then, all four issued again, revisions numbered **per sheet** (Sheet Issues/Revisions), the same call | First: `refused` naming the fourth revision and *"'D' -> 'DD'"*, nothing changed. Per sheet: `refused` saying the project numbers revisions per sheet and what each sheet would print is not worked out; nothing changed **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #907) - still owed.** Version 3's negative was a list that repeats *AA* (refused). Not run: an issued revision whose printed number would change (*D -> DD*), and numbering per sheet. |

### Ready to run (2026-12-09)

Written 2026-12-09 in a cloud session with no Revit (session J17, issue [#907](https://github.com/Ajmalpshaik/Heron-AI/issues/907)). **Nothing here has run.** Every card in this group is PROVEN now, each on a general case, so a job file runs only with `--release` - on the release the card was NOT proved on (D-131). It signs nothing; each record is `<card>@<release>`. OQ7 and OQ8 are withdrawn (D-221). Scratch copies only. Write each result into its row above.

**Job files (rolled back, or a read):**

```bash
# Revit 2024 - oq-snowdon and oq-blank-2024 open; read the file's header first (two plans to arrange by hand)
python tools/batch-prove.py tools/jobs/j17-oq-release2024-2026-12-09.yaml --release 2024 --dry-run
python tools/batch-prove.py tools/jobs/j17-oq-release2024-2026-12-09.yaml --release 2024 --session <pid>
# Revit 2020 - oq-blank open, revisions arranged by hand as its header says
python tools/batch-prove.py tools/jobs/oq-oq-blank-revit2020-2026-11-21.yaml --release 2020 --dry-run
python tools/batch-prove.py tools/jobs/oq-oq-blank-revit2020-2026-11-21.yaml --release 2020 --session <pid>
```

- [`j17-oq-release2024-2026-12-09.yaml`](../../tools/jobs/j17-oq-release2024-2026-12-09.yaml): **OQ1** positive, **OQ2** first leg (arrange-tags), **OQ5** positive and **OQ6** first leg (list-linked-models). Pass: `gap` 0.656 ft and `moved` 1 or 2; then `moved` 0 on the copy; `summary` names six links; `summary` empty on `oq-blank-2024`.
- [`oq-oq-blank-revit2020-2026-11-21.yaml`](../../tools/jobs/oq-oq-blank-revit2020-2026-11-21.yaml): **OQ13** (edit-revision-numbering-sequence). Pass: `changed` says AA, BB, CC print as before; negative refused naming *'CC' -> 'C'*.

**In the chat or by eye:**

- **OQ1, the look** - Revit 2024, `oq-blank-2024`, Level 1, the two door tags selected: *"Arrange these tags with a 2 mm gap on paper, up to 10 passes, fallback tag size 12 x 4 mm."* Press **Keep**, measure the gap on the plan, Undo. **Pass:** about 2 mm apart at 1:100 (200 mm in the model). **Fail:** touching, or 20 m apart.
- **OQ2, the 200 mm leg** - the OQ1 pair again, the same sentence with *"200 mm gap"*. Write down `moved` and the gap the reply gives; Discard. **Pass:** the gap reads 65.6 ft (20 m) - a caller's figure is scaled once, by the view. Write it down whatever it reads.
- **OQ3** - Revit 2024, `oq-snowdon`, links loaded: *"Show me the model dashboard."* **Pass:** every *Center line* row named with its parent - *"Center line (Ducts)"* or whatever it is - with sample ids; every other row with no parent; the findings line counting them as subcategories. Then Select by ID one sample id, and **write down its category from Properties** (row 5b-1355 never knew). **Fail:** a *Center line* row with no parent.
- **OQ4** - `oq-blank-2024` (its one wall from OQ1, no model line): the same sentence. **Pass:** no parent on any row, no sample ids, no *"subcategor"* in the findings line. **Fail:** any parent named.
- **OQ5, the comparison** - after the job's run: open Manage Links (Reference, Path Type, Saved Path) for all six, one link type's Room Bounding in Type Properties, one placement's Pinned and Workset in Properties; compare with the `summary` in the run record. **Pass:** every value the same, none reads NOT READ. **Fail:** any value different.
- **OQ6, second leg** - `oq-snowdon`: turn one link type's Room Bounding OFF by hand, then *"List the linked models."* **Pass:** that file reads *"Room Bounding: no"*, the others as OQ5, Manage Links unchanged. Turn it back on.
- **OQ9 - Revit 2020, kept.** `# OWNER: make oq-mep.rvt - a scratch MEP project with ONLY an architect's sample linked origin to origin (oq-arch.rvt), no spaces.` Link type Room Bounding ON (Type Properties). Type: *"Make MEP spaces from the rooms in the link oq-arch, all phases, don't update names."* Press **Keep**, open a Space schedule. **Pass:** one space made per placed linked room, none NO AREA, each with an area and its room's number and name. **A space reading NO AREA here is the finding row 5b-1125 waited for:** write its id and line. Undo.
- **OQ10 - the same, Room Bounding OFF**, no walls in `oq-mep`: the same sentence. **Pass:** nothing counted as made; each space in no-area with *"its link is NOT Room Bounding in this model"*. Discard.
- **OQ11 - Revit 2020, `oq-blank`.** Manage > Object Styles: give Generic Models a material, write its name down. Type: *"List the category Generic Models with its Object Styles."* **Pass:** the row ends *"\| <that material> \| Model"*; each subcategory row ends with its own material or *none*, and *Model*. **Fail:** another material, or no kind column.
- **OQ12** - in a scratch Generic Annotation family: *"List the category Generic Annotations with its Object Styles."*; then in `oq-blank`, Doors with no material set: *"List the category Doors with its Object Styles."* **Pass:** every Generic Annotations row's material `-`, kind *Annotation*; the Doors row's material *none*.
- **OQ13, the look** - after the job, if wanted: the same change kept once in the chat (*"Change the Alphanumeric revision numbering's custom list to AA, BB, CC, DD, EE."*), Keep, read a sheet's revision schedule (AA, BB, CC, **DD**), Undo.
- **OQ14** - `oq-blank`, the fourth revision ticked **Issued** too: the same sentence. **Pass:** refused naming the fourth revision and *'D' -> 'DD'*, nothing changed. Then Sheet Issues/Revisions numbering **per sheet**, all four issued, the same sentence. **Pass:** refused, saying per-sheet numbering cannot be worked out; nothing changed. Put the settings back.

**Signing, once OQ1 to OQ14 pass:** each card's proof is written by `tools/batch-prove.py` with the owner, and
`heron-status` set to PROVEN in the same change - never by a session, and never on a working model.
