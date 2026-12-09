# Needs checking — Group OK

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone. **The
> register's rules, and every group's place in it, are on that page.** A new row for this group goes in
> this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads it back
> into the register for every tool that reads it, so a row here is seen exactly as it was seen there.

## Group OK - reference planes on a coloured subcategory: CREATE_LINE_STYLE version 3 and SET_FAMILY_PLANE_REFERENCE version 2, DRAFT until proved (2026-11-17)

**Tracked as GitHub issue [#1034](https://github.com/Ajmalpshaik/Heron-AI/issues/1034) since 2026-11-19** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Matched to the recorded proofs, 2026-12-03 (session R4, a cloud session with no Revit; issue #1034).** Struck now: OK4 (OK1 to OK3 were struck already). Still owed: OK5, OK6. Both cards are PROVEN since 2026-11-23 (`create-line-style` and `set-family-plane-reference` version 2, *fp-scratch2*, **Revit 2020**, session 35764, signed on the owner's word), so the "owner signs both cards" step is done; the two decisions for the owner in the issue are not checks. Each item below was read against the proof block on its card as `main` holds it; nothing was run again and nothing was signed. An item is struck only where a recorded run on a named model ran its own case, positive and negative, on the release it asks.

**Why:** the owner's standing rule of 2026-11-17 - in every family the outline and centre reference planes
stay on Reference Planes (green by default) and every other plane goes on a gray subcategory, *"Secondary
References"*, RGB 128,128,128. No tool made a subcategory of Reference Planes or set a plane's Subcategory
([row 5b-1849](../fragment-issues/row-5b-1849.md)). Two PROVEN cards were widened, never a third made:

- [`create-line-style`](../../brain/fragments/create-line-style/fragment.yaml) **version 3** - optional
  `parentCategory` (absent `none`): a subcategory under any category that takes one, Reference Planes above
  all. Left out, version 2 to the letter.
- [`set-family-plane-reference`](../../brain/fragments/set-family-plane-reference/fragment.yaml) **version 2** -
  optional `subcategories` (per plane) and `otherPlanesSubcategory` (every plane that is not an outline or
  centre plane), each plane's Subcategory read before and after; `planes` became optional.

Both are **DRAFT again at a new version, their old proof blocks kept on the cards as the record of what they
proved** ([D-30](../DECISIONS.md)). Both compile on all eight releases (2026-11-17, cloud container, no
Revit). **Nothing here has run in Revit.** The proof is the owner's, on his PC.

**The rig, every row:** a new family from the metric *Generic Model* template, saved as a scratch file. Run
in this order; each row's setup is the row before it. Everything runs inside the rolled-back run unless the
row says *kept*.

| Row | What to check | Pass when |
|---|---|---|
| ~~**OK1**~~ | `create-line-style` v3 - the subcategory is made. `styleName=Secondary References`… — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | Positive `madeNew true`, findings "Made subcategory "Secondary References" of Reference… |
| ~~**OK2**~~ | `create-line-style` - nothing older moved. Version 2's own positive case unchanged (a line style… — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | First: a line style under Lines, as the kept proof read. |
| ~~**OK3**~~ | *`set-family-plane-reference` v2 - what Revit STORES for "Reference Planes itself" is not documented.* With OK1 kept and a plane `Insert` (CREATE_REFERENCE_PLANES): `subcategories=Insert=Secondary References`, then `subcategories=Insert=Reference Planes` | Each call `onSubcategory 1` and Properties > Subcategory reads so. The second's finding *"Reference Planes itself was written as ..."* is the answer - **record which value it names**, and on which release **NOT RUN 2026-11-20:** it needs OK1 KEPT, and a DRAFT card cannot be kept from the command line (`fragment --apply` refuses a DRAFT) - morning work, through `try-once` with the owner at Keep. **HELD 2026-11-20, later the same evening, Revit 2020 (build 20191106_1200, add-in 0.2.0.0), *Column Scratch 1044*:** OK1 kept, then a plane `Insert` made with `CREATE_REFERENCE_PLANES planes=Insert=350 axis=left-right` (kept, *"at X = 350 mm"*), the family saved. (1) `subcategories=Insert=Secondary References` through `try-once`, **KEPT by the owner** - changed 1, onSubcategory 1, *"1 plane(s) moved to another subcategory of Reference Planes, 1 asked"*; Ajmal PS read Properties > Subcategory = Secondary References. (2) `subcategories=Insert=Reference Planes`, rolled back - changed 1, onSubcategory 1, and the answer this row waits on: **"Reference Planes itself was written as no subcategory (-1) - what Revit took on this release, read back."** - on Revit 2020. Negative on the kept model (`validate --kept`, `subcategories=Insert=No Such Subcategory`): changed 0, refused *"... has no subcategory named \"No Such Subcategory\" - this family has Reference Planes, Secondary References ..."*. Proof draft `brain/proof-drafts/set-family-plane-reference.yaml` rewritten from the kept run - **not signed**. |
| ~~**OK4**~~ | *The owner's rule, in one call.* Planes `Box Left`, `Box Right`, `Insert` made; `planes=Box Left=Left; Box Right=Right`, `otherPlanesSubcategory=Secondary References`. **Negative:** `otherPlanesSubcategory=No Such Subcategory` | Positive: `Insert` (and every other plane that is not an outline or centre plane) `Subcategory Reference Planes -> Secondary References`; `Box Left`, `Box Right`, `Center (Left/Right)`, `Center (Front/Back)` named in findings as left on Reference Planes; gray and green in Ref. Level; every plane's Is Reference and Defines Origin read back as asked. Negative refused, listing the subcategories and naming CREATE_LINE_STYLE, **no plane's Subcategory changed** **Held 2026-11-20 on Revit 2020 (build 20191106_1200, add-in 0.2.0.0), *Column Scratch 1044* (made from `Metric Column.rft` by `CREATE_FAMILY_DOCUMENT` in `%TEMP%\heron-work\issues-1120`), for issue [#1034](https://github.com/Ajmalpshaik/Heron-AI/issues/1034), each run rolled back,** `validate --write` with `CREATE_LINE_STYLE` (OK1's values) as a setup step in the same rolled-back group, the template's own planes instead of Box Left / Box Right / Insert: positive `planes=Left=Left; Right=Right otherPlanesSubcategory=Secondary References` - changed 1, onSubcategory 1, *"1 plane(s) moved to another subcategory of Reference Planes, 1 asked"*, *"The outline and centre planes left on Reference Planes: "Center (Front/Back)", "Center (Left/Right)", "Left", "Right", "Back", "Front""*; negative `otherPlanesSubcategory=No Such Subcategory` - changed 0, refused *"Nothing was changed. Reference Planes has no subcategory named "No Such Subcategory" - this family has Reference Planes, Secondary References. CREATE_LINE_STYLE with parentCategory "Reference Planes" makes one ..."*. Proof draft `brain/proof-drafts/set-family-plane-reference.yaml` written from this run, **not signed**. Not struck: the planes OK4 names were not made, and the gray and green were not looked at in Ref. Level. **PASSED - matched 2026-12-03 (R4, a cloud session, no Revit; issue #1034) to a recorded run; nothing was run again.** The results table below reads PASS, signed, 2026-11-23, Revit 2020, *fp-scratch2*: positive `changed 4`, `onSubcategory 2`, *Insert* moved to *Secondary References*, the *Box Left* and *Box Right* references read back; negative `otherPlanesSubcategory=No Such Subcategory`, `changed 0`, nothing moved. `set-family-plane-reference` is PROVEN at version 2 on that run. The gray-and-green look in Ref. Level is not recorded, as for OK1. |
| **OK5** | *`set-family-plane-reference` - version 1 unchanged.* Its first kept case: `planes=Box Left=Left; Box Right=Right`, nothing else | `changed 2`, `onSubcategory 0`, `planeReport` as the kept proof read it, every plane's Subcategory as before **Seen 2026-11-20 on Revit 2020 (build 20191106_1200, add-in 0.2.0.0), *Column Scratch 1044* (made from `Metric Column.rft` by `CREATE_FAMILY_DOCUMENT` in `%TEMP%\heron-work\issues-1120`), for issue [#1034](https://github.com/Ajmalpshaik/Heron-AI/issues/1034), each run rolled back:** `planes=Left=Left; Right=Right` alone - changed 0 (*"0 plane(s) changed and 2 setting(s) already as asked"* - the template's Left and Right are already those references), onSubcategory 0, nothing moved. Not struck: version 1's own kept case (changed 2) is another family. **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #1034) - still owed.** Version 1's planes-only case is still unrun on a family that has *Box Left* and *Box Right*: the 2026-11-20 run read `changed 0` on the template's own planes, and the 2026-11-23 call carried `otherPlanesSubcategory` as well. |
| **OK6** | *The method.* A family built end to end through `heron_method family-creation`, from a few sizes | Step 5 makes Secondary References once and puts every other plane on it; the outline and centre planes stay green; a plane a later step makes (a hexagon's side planes) is put on it too **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #1034) - still owed.** The method end to end: no recorded run. |

**A second route for both:** select each plane and read Subcategory in Properties; Manage > Object Styles
by eye; one Ctrl+Z takes each call back in a single step.

**Then:** the owner signs each card from its draft ([fragment-proving skill](../../.claude/skills/fragment-proving/SKILL.md)),
and OK3's answer is written into `set-family-plane-reference`'s compatibility note.

### Results, 2026-11-23 - Revit 2020, session 35764, scratch family `fp-scratch2` (Metric Generic Model, `%TEMP%\heron-work\fam-prove`)

| Row | Result |
|---|---|
| OK1 | **PASS, signed.** `create-line-style` v3 run once through `try-once` and KEPT by the owner: *"Made subcategory "Secondary References" of Reference Planes"*, read back colour 128,128,128, weight 1, pattern Solid. Negative (`validate --write --kept`), `parentCategory=No Such Category`: *"This family has no category named "No Such Category", so NOTHING WAS CHANGED ..."*; rolled back |
| OK4 | **PASS, signed.** Planes `Box Left` -300, `Box Right` 300, `Insert` 150 made by CREATE_REFERENCE_PLANES (kept). `planes=Box Left=Left; Box Right=Right`, `otherPlanesSubcategory=Secondary References`: `changed 4`, `onSubcategory 2` - *"Box Left": Is Reference Weak Reference -> Left; "Box Right" -> Right; "Insert": Subcategory Reference Planes -> Secondary References*, and an unnamed template plane (id 47) moved too. Negative `otherPlanesSubcategory=No Such Subcategory`: `changed 0`, *"Nothing was changed. Reference Planes has no subcategory named ..."*; both rolled back |
| OK2, OK3, OK5, OK6 | Not run again this day (OK1-OK3 and OK5 were HELD on 2026-11-20, see above) |

Signed on the owner's word, 2026-11-23, for a family build.

### Ready to run (2026-12-09)

Written by session J15 in a cloud session with no Revit. **Nothing here has run.** A new scratch family from the metric *Generic Model* template under `%TEMP%\heron-work`. Both cards are PROVEN on Revit 2020, so these are chat checks, not a job file.

- **OK5 - in a chat, Changes on.** Type: *"Make reference planes Box Left at -300 and Box Right at 300, left to right."* - Keep. Then: *"Set reference plane Box Left to Left and Box Right to Right."* - Keep, then read each plane in Properties, then Ctrl+Z. **Pass:** `changed 2`, `onSubcategory 0`, every plane's Subcategory as before. **Fail:** any plane's Subcategory moved.
- **OK6 - in a chat.** *"Create a family: a box 600 wide, 400 deep, 300 high, with a hexagon cut-out."* (Heron uses `heron_method family-creation`). **Pass:** Secondary References made once (RGB 128,128,128); outline and centre planes stay green; every other plane - the hexagon's side planes included - on Secondary References (select each, Properties > Subcategory). **Fail:** any non-outline plane left green.
