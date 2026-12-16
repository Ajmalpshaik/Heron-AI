# Needs checking — Group DZ

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-10-14 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group DZ - Object Styles read back: `LIST_CATEGORIES` version 2, each category's and subcategory's line colour, weights and pattern (2026-10-14)

**Tracked as GitHub issue [#987](https://github.com/Ajmalpshaik/Heron-AI/issues/987) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Reconciled against main 2026-12-03 (R3, a cloud session, no Revit; nothing was run).** `list-categories` moved from version 2 to version 4 and is PROVEN there (2026-11-24, Night Rig 1124, Revit 2024, categories Walls, negative by tracking). That proof is a Revit 2024 project read; the Revit 2020 family arrangement here, every-subcategory reads, and Revit 2027 were not run on it. DZ1 (arrangement) and DZ7 (routing words) are unchanged.

**What changed.** `LIST_CATEGORIES` (FRG-DOC-031, a READ) reports, besides version 1's names, bindable count and
sub-category total, `objectStyles`: one row per line for every category - and, in a family open in the Family
Editor, the family's own category and every subcategory of it first - with its projection line colour, projection
line weight, cut line weight where the category is cut and projection line pattern, read off the category itself
as Manage > Object Styles shows them. `familySubcategories` counts the family's own subcategories. An optional
`everySubcategory` lists every other category's subcategories too; left out it is false, and names, bindable and
the first finding read exactly as version 1's. Before this nothing read a category's own graphics, so questions
about them were answered by writes ([FRAGMENT-ISSUES 5b-464](../fragment-issues/section-5b-rows-451-475.md)).

**What is proved and what is not.** **Nothing below has run in Revit.** Measured without Revit on 2026-10-14: every
fragment compiles on all eight releases, 2020 to 2027; every member version 2 adds was read off
`tools/api-surface` for all eight; the job file reads `1 WOULD RUN` under `batch-prove --dry-run`. **Two things
are claims until a run settles them:** that an internal category has no Object Styles row (DZ6), and that a
project's one-row-per-category answer is small enough to carry in a reply (DZ4).

Never on a working family or project, and never on the modeller's own signature family. With
`HERON_CLIENT_ID=heron-pc`, `--session <process id>` when two Revits are connected, and `< /dev/null` on every
line. The live Heron reads `main`'s cards, so until this is merged version 2 runs through the bridge client from
the branch.

| # | Run | Look for |
|---|---|---|
| **DZ1** | Arrange on **Revit 2020**: "Heron Object Styles Test" and "Heron No Subcategory Test" as the header of [`list-categories-object-styles-2026-10-14.yaml`](../../tools/jobs/list-categories-object-styles-2026-10-14.yaml) describes - a Generic Annotation family with one subcategory "Signature" set to 0,0,255, weight 2, Solid, and a Generic Model family with nothing under its category | Manage > Object Styles in each, read and written down BEFORE the run: Generic Annotations > Signature 0,0,255, 2, Solid; Generic Models with no row under it |
| **DZ2** | `python tools/batch-prove.py tools/jobs/list-categories-object-styles-2026-10-14.yaml` | PASS. Positive: `familySubcategories` 1, `objectStyles` opening *"This family's own category, Generic Annotations, and its 1 subcategory(ies) are the first 2 row(s)"*, then the column line, then the Generic Annotations row and *"Generic Annotations > Signature \| 0,0,255 \| 2 \| - \| Solid"*. Negative: `familySubcategories` 0, *"it has no subcategories, so its own row stands alone"*, and no *"Generic Models > "* row **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 4.** `LIST_CATEGORIES` moved on since this check was written. The version 4 proof is a Revit 2024 project read of Walls; this item's family or project case was not run on it. |
| **DZ3** | The second route: Manage > Object Styles in "Heron Object Styles Test", Annotation Objects tab, read by eye against DZ2's two rows | Line Weight, Line Color and Line Pattern the same on both rows - a colour or weight that differs is a defect in the read, not in the dialog **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 4.** `LIST_CATEGORIES` moved on since this check was written. The version 4 proof is a Revit 2024 project read of Walls; this item's family or project case was not run on it. |
| **DZ4** | A scratch **project**, `everySubcategory` left out | one row per category and NO row with " > " in it; the first line naming how many subcategories were not listed; names, bindable and the first finding the same sentence version 1 printed. Record the reply's length in characters - one row per category has to fit a reply **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 4.** `LIST_CATEGORIES` moved on since this check was written. The version 4 proof is a Revit 2024 project read of Walls; this item's family or project case was not run on it. |
| **DZ5** | The same project, `everySubcategory` true | Walls > Common Edges and Doors > Frame/Mullion among the rows; a number in the cut column for Walls and "-" for an annotation category such as Generic Annotations; nothing in the first line about subcategories left out. Record the reply's length - this is the long answer **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 4.** `LIST_CATEGORIES` moved on since this check was written. The version 4 proof is a Revit 2024 project read of Walls; this item's family or project case was not run on it. |
| **DZ6** | DZ4's top-level rows counted against Object Styles' own tabs in the same project, Model + Annotation + Analytical Model + Imported added up | the same number. A difference is recorded with the tab the extra or missing rows sit on: it means the "internal categories have no row" rule is wrong **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 4.** `LIST_CATEGORIES` moved on since this check was written. The version 4 proof is a Revit 2024 project read of Walls; this item's family or project case was not run on it. |
| ~~**DZ7**~~ | After the merge, on the live Heron: `heron_lookup` with *"what colour are the lines in this family"*, *"what colour is the signature subcategory"*, *"what line weight is the hidden lines subcategory"* and *"list the object styles in this family"* | each answered LIST_CATEGORIES - a READ - not a write **RUN 2026-12-16 (a cloud session, no Revit; `heron_lookup` on this checkout's library, branch `claude/modest-brahmagupta-qwxy17` at 594d5f16 - the cards it reads are main's; asked both with `question` and without, so writes were offered).** **PASS.** All four - *"what colour are the lines in this family"*, *"what colour is the signature subcategory"*, *"what line weight is the hidden lines subcategory"*, *"list the object styles in this family"* - resolve to `LIST_CATEGORIES` (FRG-DOC-031, PROVEN, READ), *matched by identity*, so no backend changes them. Struck on that. |
| **DZ8** | DZ2 on **Revit 2024** and **2027** | the same answers - compiled on all eight, run on none **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 4.** `LIST_CATEGORIES` moved on since this check was written. The version 4 proof is a Revit 2024 project read of Walls; this item's family or project case was not run on it. |
| ~~**DZ9**~~ | The signature, on the owner's word only, after DZ2 to DZ6 — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | `python brain/heron_validate.py accept list-categories --by "Ajmal PS"` Struck… |

### Ready to run (2026-12-09)

Written by J10 in a cloud session with no Revit - **nothing here has been run.** `list-categories` is
PROVEN at version 4 on Revit 2024 (a project read of Walls). All of this is reading: no Keep box.

- **DZ1 - arrange on Revit 2020, by hand.** "Heron Object Styles Test" (Metric Generic Annotation; in Object
  Styles make subcategory *Signature*, 0,0,255, weight 2, Solid) and "Heron No Subcategory Test" (Metric
  Generic Model, nothing under Generic Models). Write down both Object Styles rows before the run.
- **DZ2 and DZ8 (2027) - the job file, proof on another release.** Both families open in Revit 2020:

  ```bash
  python tools/batch-prove.py tools/jobs/list-categories-object-styles-2026-10-14.yaml --release 2020 --dry-run
  python tools/batch-prove.py tools/jobs/list-categories-object-styles-2026-10-14.yaml --release 2020 --session <pid>
  ```

  The same with `--release 2027` in Revit 2027, if it is on the PC. **Pass:** positive `familySubcategories` 1
  and the row *Generic Annotations > Signature | 0,0,255 | 2 | - | Solid*; negative `familySubcategories` 0
  and no *Generic Models >* row. `NEG NOT EMPTY` naming only `names`, `bindable` or `objectStyles` is the
  known always-filled case (row 5b-630) - read the two numbers above, they decide.
  **DZ8 on Revit 2024** (the proof's own release - `batch-prove` says ALREADY): the same two families made
  in 2024, then in the chat *"List the object styles in this family"* in each. **Pass:** the same rows.
- **DZ3 - a look.** Object Styles > Annotation Objects in "Heron Object Styles Test" against DZ2's two rows.
  **Pass:** weight, colour and pattern identical.
- **DZ4, DZ5, DZ6 - a scratch project, in the chat.** *"List the categories and their object styles in this
  project."* then *"... with every subcategory."* **Pass (DZ4):** one row per category, no " > " row, the
  first line saying how many subcategories were left out - write the reply's length. **(DZ5):** Walls >
  Common Edges and Doors > Frame/Mullion listed, a cut number for Walls, "-" for Generic Annotations.
  **(DZ6):** DZ4's row count equals Model + Annotation + Analytical Model + Imported rows in Object Styles;
  a difference is written down with the tab it sits on.
- **DZ7 - routing, on the live Heron.** In the chat type each, and see which tool answers (no Revit change
  should be offered): *"what colour are the lines in this family"*, *"what colour is the signature
  subcategory"*, *"what line weight is the hidden lines subcategory"*, *"list the object styles in this
  family"*. **Pass:** each answered by LIST_CATEGORIES, a read. **Fail:** a write offered.
