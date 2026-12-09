# Needs checking — Group DY

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-10-14 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group DY - a family's own subcategory given a colour, a weight and a pattern: `CREATE_LINE_STYLE` version 2, `familyCategory` (2026-10-14)

**Tracked as GitHub issue [#989](https://github.com/Ajmalpshaik/Heron-AI/issues/989) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Reconciled against main 2026-12-03 (R3, a cloud session, no Revit; nothing was run).** `create-line-style` moved from version 2 (when these checks were written) to version 4, PROVEN (proof 2026-11-23, `fp-scratch2`, Revit 2020). That proof made a subcategory under Reference Planes with a negative on a missing parent category; it did not run `familyCategory` on a Generic Annotation family, `updateExisting`, a Generic Model family or Revit 2024 and 2027. Each run below is asked again on version 4; DY1 (arrangement) is unchanged.

**What changed.** `CREATE_LINE_STYLE` (FRG-VIEW-126) takes an optional `familyCategory`. True, in a family open in
the Family Editor, it makes or changes a subcategory of the family's own category - Manage > Object Styles there,
the Annotation Objects or Model Objects tab - with the colour, projection weight and pattern a line style takes,
`updateExisting` meaning what it meant; the category's own name, or "none", is the category itself. Left out, it
is a line style under Lines, as version 1 ([FRAGMENT-ISSUES 5b-463](../fragment-issues/section-5b-rows-451-475.md)).
The first use: the blue of the modeller's signature, drawn by `DRAW_FAMILY_DETAIL_LINES` on Generic Annotations >
Signature and set by hand on 2026-10-14. `detail-family-creation` step 3 and `family-creation` step 12 now name it.

**What is proved and what is not.** **Nothing below has run in Revit.** Measured without Revit on 2026-10-14:
every fragment compiles on all eight releases, 2020 to 2027; the members it adds were read off
`tools/api-surface` for 2020, 2024 and 2027; the job file reads `1 WOULD RUN` under `batch-prove --dry-run`, and
Group DL's job still builds the same command for version 1's line-style leg; `heron_method` serves both methods
with `CREATE_LINE_STYLE` and nothing missing on Revit 2020; routing was measured against `main` on both backends
and is recorded in the row.

Never on a working family, and never on the modeller's own signature family. With `HERON_CLIENT_ID=heron-pc`,
`--session <process id>` when two Revits are connected, and `< /dev/null` on every line. The live Heron reads
`main`'s cards, so until this is merged version 2 runs through the bridge client from the branch, as Group DX's did.

| # | Run | Look for |
|---|---|---|
| **DY1** | Arrange on **Revit 2020**: "Heron Signature Test" as the header of [`line-style-family-category-2026-10-14.yaml`](../../tools/jobs/line-style-family-category-2026-10-14.yaml) describes - a new Metric Generic Annotation family, three or four lines drawn by `DRAW_FAMILY_DETAIL_LINES` with subcategory `Signature` | Manage > Object Styles > Annotation Objects lists Generic Annotations > Signature, black, weight 1, Solid |
| **DY2** | `python tools/batch-prove.py tools/jobs/line-style-family-category-2026-10-14.yaml` | positive: `madeNew` false, `readBack` *"colour 0,0,255, weight 1, pattern Solid"*, *"Updated subcategory "Signature" of Generic Annotations"*; negative (`updateExisting` false): refused, *"already has a subcategory named "Signature""*, `style` empty. Object Styles afterwards: Signature black again - rollback has failed on this PC before (BD1) **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 4.** `CREATE_LINE_STYLE` moved on since this check was written. The version 4 proof did not use `familyCategory`; this item's case was not run on it. |
| **DY3** | A scratch PROJECT in front: the same call, `styleName` "Heron Signature Test", `familyCategory` true - every value given, as in the job file; `weight` and `patternName` are never optional | refused, *"is a project, not a family open in the Family Editor"*; Manage > Additional Settings > Line Styles has no "Heron Signature Test" **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 4.** `CREATE_LINE_STYLE` moved on since this check was written. The version 4 proof did not use `familyCategory`; this item's case was not run on it. |
| **DY4** | DY2's positive KEPT, through `revit_change` in the test family | the lines blue in the family's view and Signature 0,0,255 in Object Styles - the second route - and one Ctrl+Z puts it back in one step **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 4.** `CREATE_LINE_STYLE` moved on since this check was written. The version 4 proof did not use `familyCategory`; this item's case was not run on it. |
| **DY5** | In the test family, `styleName` "Heron New Sub", colour 255,0,0, weight 3, `patternName` "Solid", `familyCategory` true | `madeNew` true, `readBack` *"colour 255,0,0, weight 3, pattern Solid"*, a new row under Generic Annotations. Run it once more with `patternName` "" and read what Revit holds for a pattern nobody set - *Solid* or *(none)* **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 4.** `CREATE_LINE_STYLE` moved on since this check was written. The version 4 proof did not use `familyCategory`; this item's case was not run on it. |
| **DY6** | In the test family, `styleName` "none", colour 0,128,0, weight 0, `patternName` "", `updateExisting` true, `familyCategory` true | *"Updated the family's own category "Generic Annotations""*, the category's own row green in Object Styles **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 4.** `CREATE_LINE_STYLE` moved on since this check was written. The version 4 proof did not use `familyCategory`; this item's case was not run on it. |
| **DY7** | In a Generic Model family, `styleName` "Heron Model Sub", colour 0,0,255, weight 2, `patternName` "", `familyCategory` true | Object Styles > Model Objects lists it with projection weight 2; its cut weight is Revit's default - this tool does not set one **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 4.** `CREATE_LINE_STYLE` moved on since this check was written. The version 4 proof did not use `familyCategory`; this item's case was not run on it. |
| **DY8** | Version 1 unchanged: Group DL's DL2 line-style leg, `familyCategory` left out | made then refused exactly as DL2 says **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 4.** `CREATE_LINE_STYLE` moved on since this check was written. The version 4 proof did not use `familyCategory`; this item's case was not run on it. |
| **DY9** | DY2 on **Revit 2024** and **2027** | the same answers - compiled on all eight, run on none **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 4.** `CREATE_LINE_STYLE` moved on since this check was written. The version 4 proof did not use `familyCategory`; this item's case was not run on it. |
| ~~**DY10**~~ | The signature, on the owner's word only, after DY2 to DY8 — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | `python brain/heron_validate.py accept create-line-style --by "Ajmal PS"`. |

**Written back 2026-11-12, read in a cloud container (no Revit) - nothing was run here.** Since this group was
written: `CREATE_LINE_STYLE` reads PROVEN on its card, at version 2 - its `proof` block is signed by Ajmal PS,
2026-10-18, on Family1, Revit 2020, session 13520. So where this page calls a card named here DRAFT, or says nothing
has run in Revit, that was true when it was written and is out of date as a statement about the card. Whether DY1 to
DY10 were what that proof ran is NOT sorted here: for the owner.

### Ready to run (2026-12-09)

Written by J10 in a cloud session with no Revit - **nothing here has been run.** `create-line-style` is
PROVEN at version 4 on Revit 2020 (no `familyCategory` in that proof). Every command below rolls back except
DY4. `<pid>` from `python mcp/client/heron_bridge_client.py list`; `HERON_CLIENT_ID=heron-pc` set.

- **DY1 - arrange, by hand or in the chat.** A new family from the Metric Generic Annotation template, saved
  as "Heron Signature Test", with three or four detail lines on subcategory *Signature* (in the chat: *"Draw
  three detail lines in this family on the subcategory Signature."*, Keep). **Pass:** Manage > Object Styles >
  Annotation Objects lists Generic Annotations > Signature, black, weight 1, Solid.
- **DY2 and DY9 - the job file, on Revit 2024 (and 2027 if on the PC), as a proof on another release.** The
  same family made in that release:

  ```bash
  python tools/batch-prove.py tools/jobs/line-style-family-category-2026-10-14.yaml --release 2024 --dry-run
  python tools/batch-prove.py tools/jobs/line-style-family-category-2026-10-14.yaml --release 2024 --session <pid>
  ```

  **Pass:** `PASS`; positive `madeNew` false and readBack *colour 0,0,255, weight 1, pattern Solid*;
  negative refused *already has a subcategory named "Signature"*. Object Styles after: Signature black.
  **On Revit 2020** (the proof's own release, where `batch-prove` says ALREADY) DY2 is one rolled-back call:
  `python mcp/client/heron_bridge_client.py fragment --session <pid> --in "Heron Signature Test" --write --set styleName=Signature --set "colour=0,0,255" --set weight=1 --set patternName=Solid --set updateExisting=true --set familyCategory=true create-line-style`
- **DY3 - a scratch project in front, rolled back.** The DY2 command with `--in "<the project's title>"`
  and `--set "styleName=Heron Signature Test"`. **Pass:** refused, *is a project, not a family open in the
  Family Editor*; no "Heron Signature Test" in Manage > Additional Settings > Line Styles.
- **DY4 - kept, in the chat, in "Heron Signature Test".** Type: *"Set the Signature subcategory of this
  family to colour 0,0,255, weight 1, Solid."* Press **Keep**. **Pass:** the lines blue in the view, Object
  Styles shows 0,0,255; one Ctrl+Z puts it back. **Fail:** two undo steps, or the lines stay black.
- **DY5, DY6 - rolled back, "Heron Signature Test" in front.**
  `... fragment --session <pid> --write --set "styleName=Heron New Sub" --set "colour=255,0,0" --set weight=3 --set patternName=Solid --set updateExisting=false --set familyCategory=true create-line-style`
  then the same with `--set patternName=`. **Pass:** `madeNew` true, readBack *colour 255,0,0, weight 3,
  pattern Solid*; the second: write down what pattern Revit reports (Solid or none).
  DY6: `--set styleName=none --set "colour=0,128,0" --set weight=0 --set patternName= --set updateExisting=true --set familyCategory=true`.
  **Pass:** *Updated the family's own category "Generic Annotations"*.
- **DY7 - a new Generic Model family in front, rolled back.** `--set "styleName=Heron Model Sub" --set "colour=0,0,255" --set weight=2 --set patternName= --set updateExisting=false --set familyCategory=true`.
  **Pass:** made, projection weight 2; write down the cut weight Revit gave it.
- **DY8 - version 1 unchanged.** Group DL's line-style leg (DL2) on its scratch project:
  `--set "styleName=Heron Setout" --set "colour=0,0,255" --set weight=3 --set patternName=Dash` - made; and
  `--set "styleName=Heron Setout Bad" ... --set "patternName=No Such Pattern"` - refused. `familyCategory` left out.
  **Pass:** made then refused, as DL2 says, under Lines.
