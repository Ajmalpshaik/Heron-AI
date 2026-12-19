# Needs checking — Group FU

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-10-17 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group FU - one Object Styles row by name: `LIST_CATEGORIES` version 3, `categories` narrows the answer, a missing name gets the nearest names (2026-10-17)

**Tracked as GitHub issue [#987](https://github.com/Ajmalpshaik/Heron-AI/issues/987) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Reconciled against main 2026-12-03 (R3, a cloud session, no Revit; nothing was run).** `list-categories` moved from version 3 (when these checks were written) to version 4 and is PROVEN there (2026-11-24, Night Rig 1124, Revit 2024): categories Walls gave 15 style rows, Doors 12, with the negative by tracking. The misspelt-name, nearest-names, family and Revit 2020 cases below were not run on it. FU1 (arrangement) and FU9 (routing words) are unchanged.

To check one subcategory's line colour in a family - Generic Annotations > Signature, before and after
`CREATE_LINE_STYLE` recoloured it - `LIST_CATEGORIES` version 2 printed every Object Styles row, all 303 of them,
each time ([FRAGMENT-ISSUES 5b-630](../fragment-issues/section-5b-rows-626-650.md)). (Groups up to FP were taken by other
groups, merged or open, when this was written - FE on another branch - and more sessions were running, so this group skipped to FU.)

**What changed.** `LIST_CATEGORIES` (FRG-DOC-031, a READ) takes an optional `categories`: the categories and
subcategories to report, comma separated - *"Generic Annotations"* is that category's own row and every
subcategory of it, *"Generic Annotations > Signature"* is that one row, and a bare name no category has is every
subcategory of that name. Capitals and extra spaces are forgiven. Left out it is *"all"* (`absent: all` on the
card), and *"all"* or an empty value is version 2's answer exactly. A name the document has not got gets the
nearest names it has and **no table** - one line, no column line - so it never reads as "nothing there". A new
count, `styleRows`, says how many rows came back. `CREATE_LINE_STYLE` is unchanged; its card now says its
`readBack` already shows a recoloured subcategory's colour, weight and pattern, so a chat need not read again
after a recolour.

**What is proved and what is not.** **Nothing below has run in Revit.** Measured without Revit on 2026-10-17:
every fragment compiles on all eight releases, 2020 to 2027; the narrowing code itself, cut out of the fragment
unchanged and run against stand-in categories, gave one row for *"Generic Annotations > Signature"*, the same
row for *"  generic   annotations>SIGNATURE "*, and for *"Generic Models > Signature"* in a family with no
subcategory `styleRows` 0 and one line with no column line; both job files read `1 WOULD RUN` under
`batch-prove --dry-run`. **What only Revit can settle:** that Revit's own names and subcategories behave as the
stand-ins did (FU2, FU3), and that the nearest names a real project offers are useful (FU5).

Never on a working family or project, never on the modeller's own signature family, and **never on the 4355 job
model**. With `HERON_CLIENT_ID=heron-pc`, `--session <process id>` when two Revits are connected, and
`< /dev/null` on every line. The live Heron reads `main`'s cards, so until this is merged version 3 runs through
the bridge client from the branch.

| # | Run | Look for |
|---|---|---|
| **FU1** | Arrange on **Revit 2020**: "Heron Object Styles Test" and "Heron No Subcategory Test" as the header of [`list-categories-narrowed-2026-10-17.yaml`](../../tools/jobs/list-categories-narrowed-2026-10-17.yaml) describes - [Group DZ](group-dz.md)'s two scratch families, so one arrangement serves both groups | Manage > Object Styles in each, read and written down BEFORE the run: Generic Annotations > Signature 0,0,255, 2, Solid; Generic Models with no row under it |
| **FU2** | `python tools/batch-prove.py tools/jobs/list-categories-narrowed-2026-10-17.yaml` | Positive: `styleRows` 1 and `objectStyles` *"Object Styles, 1 row(s) ... Only the name(s) asked: Generic Annotations > Signature."*, the column line, then ONE row, *"Generic Annotations > Signature \| 0,0,255 \| 2 \| - \| Solid"*. Negative: `styleRows` 0, `familySubcategories` 0 and ONE line, *"... Generic Models has no subcategory "Signature" - it has no subcategories at all ..."*, with no column line. **The runner will most likely print `NEG NOT EMPTY`** naming `names`, `bindable` and `objectStyles`, which are filled in every document - read those three numbers above in the run record; they decide it **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 4.** `LIST_CATEGORIES` moved on since this check was written. Version 4's proof narrowed to Walls and Doors on Revit 2024; this item's case was not run. |
| **FU3** | In "Heron Object Styles Test", `categories` set to *"Generic Annotations"*, then to *"  generic   annotations>SIGNATURE "* | 2 rows (Generic Annotations and its Signature), then the same 1 row as FU2 - capitals and spaces forgiven **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 4.** `LIST_CATEGORIES` moved on since this check was written. Version 4's proof narrowed to Walls and Doors on Revit 2024; this item's case was not run. |
| **FU4** | The same family, `categories` *"Signiture"* (misspelt), then *"Generic Annotations > Stamp"* | `styleRows` 0, one line and no column line each time; the nearest names open with *Generic Annotations > Signature* **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 4.** `LIST_CATEGORIES` moved on since this check was written. Version 4's proof narrowed to Walls and Doors on Revit 2024; this item's case was not run. |
| **FU5** | A scratch **project**, `categories` *"Hidden Lines"*, then *"Walls > Common Edges, Doorz"* | First: one row per category that has a Hidden Lines subcategory, each as *"Category > Hidden Lines"*. Second: the Walls > Common Edges row, and the line naming *"Doorz"* with Doors among its nearest names. Record whether the nearest names would have helped a modeller **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 4.** `LIST_CATEGORIES` moved on since this check was written. Version 4's proof narrowed to Walls and Doors on Revit 2024; this item's case was not run. |
| **FU6** | The same project, `categories` left out | the same answer version 2 gives - DZ4's - and `styleRows` equal to its row count **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 4.** `LIST_CATEGORIES` moved on since this check was written. Version 4's proof narrowed to Walls and Doors on Revit 2024; this item's case was not run. |
| **FU7** | The second route: Manage > Object Styles > Annotation Objects in "Heron Object Styles Test", read by eye against FU2's one row | Line Weight, Line Color and Line Pattern the same - a difference is a defect in the read, not in the dialog **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 4.** `LIST_CATEGORIES` moved on since this check was written. Version 4's proof narrowed to Walls and Doors on Revit 2024; this item's case was not run. |
| **FU8** | `CREATE_LINE_STYLE` with `familyCategory` and `updateExisting`, styleName *"Signature"*, colour *"255,0,0"*, on the same scratch family, through the bridge client's `validate`, which rolls a change back | the run's `readBack` says *"colour 255,0,0, weight 2, pattern Solid"* - the card's claim that no second read is needed after a recolour. Afterwards FU2's positive again: still 0,0,255, because the change was rolled back **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 4.** `CREATE_LINE_STYLE` moved on since this check was written. PROVEN at version 4 (2026-11-23, Revit 2020); `familyCategory` with `updateExisting` was not run on it. |
| **FU9** | After the merge, on the live Heron: `heron_lookup` with *"what colour is the Signature subcategory"*, *"what is the object style of walls"* and *"show the object style of Generic Annotations"* | the first two answer LIST_CATEGORIES. The third is expected to reach REMAP_LINE_STYLES on a PC without the trained model - recorded in row 5b-630, not fixed - and LIST_CATEGORIES with it **RUN 2026-12-16 (a cloud session, no Revit; `heron_lookup` on this checkout's library, branch `claude/modest-brahmagupta-qwxy17` at 594d5f16 - the cards it reads are main's; asked both with `question` and without, so writes were offered).** **FAIL on one of three.** *"what colour is the Signature subcategory"* and *"show the object style of Generic Annotations"* reach `LIST_CATEGORIES` by identity - the third no longer reaches REMAP_LINE_STYLES. *"what is the object style of walls"*, on the lexical backend, resolved to `TRANSFER_OBJECT_STYLES_BETWEEN_DOCUMENTS` (MODIFY), `LIST_CATEGORIES` second, a coin toss Heron flagged itself - recorded as [row 5b-2261](../fragment-issues/row-5b-2261.md), added to issue [#956](https://github.com/Ajmalpshaik/Heron-AI/issues/956). Not struck; the trained-model backend is the PC's to read. |
| **FU10** | FU2 on **Revit 2024** and **2027** | the same answers - compiled on all eight, run on none **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 4.** `LIST_CATEGORIES` moved on since this check was written. Version 4's proof narrowed to Walls and Doors on Revit 2024; this item's case was not run. |
| ~~**FU11**~~ | The signature, on the owner's word only, after FU2 to FU8 and Group DZ — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | `python brain/heron_validate.py accept list-categories --by "Ajmal PS"` Struck… |

### Ready to run (2026-12-09)

Written by J10 in a cloud session with no Revit - **nothing here has been run.** `list-categories` is PROVEN
at version 4 on Revit 2024. Group DZ's two families serve here (FU1 = DZ1). All reads, no Keep box. The
proof on Revit 2020 is DZ2's job file (one record per release, so FU2 is not a second job).

- **FU2 and FU10 - in the chat, "Heron Object Styles Test" in front** (Revit 2020, then 2024 and 2027 if on
  the PC): *"List the object style of Generic Annotations > Signature."* then, "Heron No Subcategory Test" in
  front, *"List the object style of Generic Models > Signature."* **Pass:** first `styleRows` 1, ONE row
  *Generic Annotations > Signature | 0,0,255 | 2 | - | Solid*; second `styleRows` 0, one line saying
  Generic Models has no subcategory, no column line.
- **FU3:** *"... of Generic Annotations"* (2 rows), then *"... of   generic   annotations>SIGNATURE "*
  (the same 1 row). **FU4:** *"... of Signiture"* and *"... of Generic Annotations > Stamp"* - 0 rows, nearest
  names opening with *Generic Annotations > Signature*.
- **FU5, FU6 - a scratch project:** *"... of Hidden Lines"* (one row per category that has it), *"... of
  Walls > Common Edges, Doorz"* (the Common Edges row and Doors among the nearest names), then no name at all
  (the same as DZ4, `styleRows` equal to its rows).
- **FU7 - a look:** Object Styles > Annotation Objects against FU2's one row. Same weight, colour, pattern.
- **FU8 - rolled back, "Heron Object Styles Test" in front:**
  `python mcp/client/heron_bridge_client.py fragment --session <pid> --write --set styleName=Signature --set "colour=255,0,0" --set weight=2 --set patternName=Solid --set updateExisting=true --set familyCategory=true create-line-style`
  **Pass:** readBack *colour 255,0,0, weight 2, pattern Solid*; FU2's question again still says 0,0,255.
- **FU9 - routing:** *"what colour is the Signature subcategory"*, *"what is the object style of walls"*,
  *"show the object style of Generic Annotations"*. **Pass:** the first two answered by LIST_CATEGORIES; the
  third may reach REMAP_LINE_STYLES as well (row 5b-630) - write down which.
