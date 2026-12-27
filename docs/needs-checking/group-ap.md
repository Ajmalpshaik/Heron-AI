# Needs checking — Group AP

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-09-24 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group AP - what three downloaded skill sets raised: a pitched roof, a name two parameters share, and two claims to settle (2026-09-24)

**Tracked as GitHub issue [#993](https://github.com/Ajmalpshaik/Heron-AI/issues/993) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**The owner's PC, Revit 2024 first, on a scratch model - never his own design.** Every row comes out of
[31 research](../31-research.md), which studied three sets of skill files the owner downloaded,
and each row says which of its findings it settles:

- [`slope-roof-edges`](../../brain/fragments/slope-roof-edges/fragment.yaml) - `SLOPE_ROOF_EDGES`, FRG-ELE-071 - a
  flat footprint roof made a gable or a hip, at a pitch given in degrees
- [`building-shell`](../../brain/skills/building-shell.yaml) - the skill, the order a building's shell goes up in
- [row 5b-203](../FRAGMENT-ISSUES.md#) - ten fragments that CHANGE the model with a parameter found by a
  name, now refusing a name two parameters share. Nine of them were `PROVEN` and went back to `DRAFT`,
  because the refusal is inside `impl/` and moved every fingerprint

**What is already known, and it is NOT a proof.** The new fragment and the ten repaired ones compile on all
eight releases, 2020 to 2027 (`tools/check-fragments-compile.py`, 2026-09-24, 408 fragments), and the new
one's own sentences route to it (`tools/check-routing.py --revit 2024`). **None of it has met a model.**

**The arrangement, for AP4 to AP8:** a new project from the metric architectural template with two
levels, one run of curtain wall of any type, and a copy of it saved as a scratch file. AP1 to AP3 use a
test copy of `test projject`, where `create-roof` was proved. Rows are run rolled back unless they say
otherwise, so every scratch file ends as it began.

| # | Check | Expected |
|---|---|---|
| ~~**AP1**~~ | `SLOPE_ROOF_EDGES`'s proof, on a TEST COPY of `test projject` in Revit 2024. **Make the two flat roofs first**, as the job file's header says - CREATE_ROOF kept for each, then Comments `HERON PROOF gable` on the 10000 x 6000 one and `HERON PROOF L` on the L-shaped one; each leg finds its roof by Comments, so a leftover roof is not picked up. Until 2026-10-17 the setup built the roof itself and the select ran before it existed ([row 5b-917](../fragment-issues/section-5b-rows-901-925.md)). Then `python tools/batch-prove.py tools/jobs/slope-roof-edges-test-projject-2026-09-24.yaml --dry-run --session <pid>`, and the same without `--dry-run` | **Positive** - a flat 10000 x 6000 roof on Level 2, made gable at 30 degrees: `sloped` 2, `upright` 2, `differs` empty; `readBack` names the two 10000 mm edges as eaves at 30.00 degrees with a rise of 0.5774 per 1 of run; `measuredMm` has the highest point about 2200 mm above the lowest where it was 400 mm. **About 90000 mm there would be the degrees written unconverted**, the one mistake this fragment exists to make impossible. **Negative** - the same request on an L-shaped roof: `sloped` 0, and `refused` saying its outline has six sides and no single pair of long eaves **PASSED - matched 2026-12-03 (R3, a cloud session, no Revit) to the result already recorded; nothing was run again.** `slope-roof-edges` is PROVEN at version 2 (proof 2026-11-16, Heron OE Roofs, Revit 2024, rolled back: a pitch set on chosen edges, negative edge 9 refused). It is the card's D-30 pair on another model than `test projject`; AP2 and AP3 stay owed. |
| **AP2** | The rest of `slope-roof-edges/tests/cases.yaml`, by hand in the same test copy: hip at 30; a long side drawn in two pieces; a roof drawn with Architecture, Roof by Footprint instead of by Heron; and pitch 0, pitch 100, a square outline, `mansard`, a wall selected, an extrusion roof. **Then the second route:** slope the same 10000 x 6000 roof by hand in Edit Footprint, and cut a section through both | Every expectation the case file writes down - hip `sloped` 4; two pieces `sloped` 3 and `upright` 2, because sides are counted and not sketch lines; the hand-drawn roof the same answer as Heron's; each refusal in its own words with `sloped` 0. In the section, eave and ridge at the same heights to the millimetre |
| **AP3** | AP1 on **Revit 2020**. Then, still rolled back, `create-roof` followed straight away by `slope-roof-edges` with NOTHING selected | The same answer as AP1 on 2020. **The second half measures a suspicion, not a fact:** read in `RevitFragment.Shape` and never run, the add-in hands `create-roof`'s `created` - one id - to `elements`, which is a list. Record what really comes back. A refusal in words is fine; an exception is a row **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 2 of `slope-roof-edges`.** `create-roof` (retired into `create-floor`) and `slope-roof-edges` moved on since this check was written. `create-roof` was merged into `create-floor` on 2026-11-01 (commit d0d7ca68, #777). |
| ~~**AP4**~~ | `create-roof` with the default `{3D}` view open in front - not a plan - asked for exactly what its own proof asked: Level 2, `Generic - 400mm`, a 5000 x 4000 boundary | `created` and a `measuredMm` of 5000 x 4000 on plan, base at Level 2's height - the same as its proof. **That settles, for Heron, the notes' claim that a footprint roof needs a plan view open.** A refusal or a *"Value cannot be null"* here means the claim is Heron's too, and `create-roof` owes a row **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 4 of `create-floor`.** `create-roof` (retired into `create-floor`) moved on since this check was written. The roof is now made by `create-floor`; ask the `{3D}` view question of it. |
| **AP5** | Select the curtain wall and click Edit Type; then close it and read the wall's own Properties | Write down every name printed twice. **Expected on the type:** `Layout`, `Spacing` and `Adjust for Mullion Size`, once under Vertical Grid and once under Horizontal Grid; `Interior Type`, `Border 1 Type` and `Border 2 Type`, once under Vertical Mullions and once under Horizontal Mullions. **Expected on the wall itself:** `Justification`, `Angle` and `Offset` under both grid headings. That list is what [row 5b-203](../FRAGMENT-ISSUES.md#)'s refusal has to meet on a curtain wall, so a name that is NOT there twice matters as much as one that is |
| **AP6** | `revit_parameters` on Walls, naming `Spacing` | The curtain wall's TYPE row reads `sameNameOnOneElement` 2, and the reply calls the name ambiguous. If it reads 1, the name does not repeat on this release, and AP7 and AP8 need another name from AP5's list |
| **AP7** | `duplicate-type` on the curtain wall's type; then `write-element-parameters` on the NEW type, `Spacing` = 1500; then Edit Type on the new type | `ambiguous` holds the type, `written` is 0, and BOTH Spacings read what they read before. **This is the negative case the re-proof in AP8 owes.** On a checkout from before this change the same run answered `written 1` with one of the two changed - that is the defect, and it is worth one run on `main` first to see it with your own eyes |
| **AP8** | **The re-proof of the nine that went back to `DRAFT`** - `write-element-parameters`, `copy-parameter-value`, `edit-parameter-text`, `edit-text-values`, `import-parameter-values`, `remove-parameter-value`, `renumber-sequential`, `assign-location-data`, `create-view-filters-by-value` - each with the positive its last proof ran, and the new negative. **Where the negative comes from:** a NUMBER written to a type uses AP7's curtain wall type; a TEXT field needs [P8](group-p.md)'s arrangement - a shared text parameter loaded with the same name as a built-in one and bound to the category - because the curtain wall's repeated names are numbers and choices, not text | For each: the positive as its last proof recorded it; the negative lands the element in `ambiguous`, or in the fragment's own count of names carried twice, with BOTH parameters as they were; and a fresh fingerprint (D-30). `color-by-parameter` is the tenth, was `DRAFT` already, and owes the same negative on its first proof **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION their own.** the nine cards named here moved on since this check was written. Six moved on: `write-element-parameters` v7, `copy-parameter-value` v2, `edit-text-values` v10, `renumber-sequential` v3, `assign-location-data` v4, `color-by-parameter` v2 are PROVEN again on general cases, and `edit-parameter-text`, `import-parameter-values`, `remove-parameter-value` and `create-view-filters-by-value` were retired on 2026-11-01. The new negative (a name carried twice) is not in any of those proofs. |
| **AP9** | A design option, active. Manage, Design Options: one option set with one option; make it active from the status bar. Then `create-wall`, one wall, APPLIED - and read the new wall's Design Option in Properties before pressing Undo | Record where it landed, the main model or the active option. **If it is the option, every fragment that creates anything lands there silently,** and that is a new row, not a note. This measures a claim from the notes' untried half rather than taking it |
| **AP10** | The `building-shell` skill in one chat, on a NEW project with nothing in it: *"a two-storey box 12000 by 8000 on levels at 0, 3000 and 6000; walls Generic - 200mm; one wall across each floor at 6000; a 300 slab on each floor; a room either side of it; ceilings at 2700; and a hip roof at 25 degrees"* | The host follows the skill's order and asks for anything the sentence leaves out. **The count at the skill's last step, derived from the sentence:** 3 levels; 5 walls a floor, 10 in all; 2 slabs; 4 rooms, none unenclosed; 4 ceilings; 1 roof; and a total wall length of 96000 mm on the walls' centrelines. Record every place it strays from the order - that is the evidence for or against writing the order down as steps |
| **AP11** | **The readers' [row 5b-203](../fragment-issues/section-5b-rows-201-225.md) negatives, on one scratch model.** Inside an architectural link, bind a shared `Fire Rating` to Walls, Ceilings, Structural Columns and Structural Framing beside any already there; in the host, bind a project `Space Type` to MEP Spaces and a shared `Angle` to Pipe Fittings. Then run each fragment `READERS` lists in `tests/test_same_name_guard.py` on its own 5b-203 case in its `tests/cases.yaml`, with `includeLinks` true where it takes it | Each case as its file writes it: a doubled linked Fire Rating reads `NOT READ - N parameters share that name`, never a value and never `not set`; a doubled Space Type or Angle comes back null with a finding that names the element; the two selects count the element in `ambiguous` and match nothing. **A value read from either parameter is the defect** |

### Ready to run (2026-12-09)

*Written in a cloud session with no Revit (J11, issue #993). Nothing here has been run; no result is claimed.*
`slope-roof-edges` is PROVEN at version 2 (Revit 2024), `create-floor` - which took `create-roof` in - at version 5,
and the live cards of AP8 are PROVEN again (`write-element-parameters` version 9 signed 2026-12-04, not yet
promoted). So AP3's first half is a release proof (D-131) from
[`ap-ready-revit2020-2026-12-09.yaml`](../../tools/jobs/ap-ready-revit2020-2026-12-09.yaml), and the rest are looks
in Revit through the chat. Ask to Keep **on**, on a scratch copy only; where a row says rolled back, press
**Discard**.

| # | Do | Look at | PASS | FAIL |
|---|---|---|---|---|
| AP2 | On a scratch copy holding a flat 10000 x 6000 footprint roof, selected, one at a time (press **Discard** each time): *"Make this roof a hip at 30 degrees."*; then a roof whose long side is drawn in two sketch lines: *"Make this roof a gable at 30 degrees."*; a roof drawn by hand with Roof by Footprint: the same; then *"... pitch 0"*, *"... pitch 100"*, a square outline, *"make it a mansard"*, a wall selected, an extrusion roof selected. Then slope the 10000 x 6000 roof by hand in Edit Footprint and cut a section through both | each answer; the section | hip `sloped` 4; two pieces `sloped` 3, `upright` 2; the hand-drawn roof the same answer; each refusal in its own words with `sloped` 0; eave and ridge at the same heights to the millimetre | a refusal with `sloped` above 0, or heights that differ |
| AP3 | Make *AP Roofs 2020* as the file's header says, on Revit 2020. `python tools/batch-prove.py tools/jobs/ap-ready-revit2020-2026-12-09.yaml --release 2020 --session <pid>`; `python brain/heron_validate.py review slope-roof-edges@2020`. Then the second half, rolled back: *"Make a flat roof of Generic - 400mm on Level 2, boundary 0,12000; 10000,12000; 10000,18000; 0,18000, then make it a gable at 30 degrees."* with **nothing selected** - **Discard** | the report; the second answer | `PASS`, the same answers as AP1 on 2024. Second half: **record what comes back** - a refusal in words is fine | an exception in the second half is a new row |
| AP4 | Open the default `{3D}` view and leave it in front: *"Make a flat footprint roof of Generic - 400mm on Level 2, boundary 0,0; 5000,0; 5000,4000; 0,4000."* - **Discard** after reading | the answer | `created` and `measuredMm` 5000 x 4000 on plan, base at Level 2 - a footprint roof does not need a plan view open | a refusal or *"Value cannot be null"* - `create-floor` then owes a row |
| AP5 | Select the curtain wall, Edit Type; close; read the wall's own Properties | names printed twice | the type: `Layout`, `Spacing`, `Adjust for Mullion Size` under both grids; `Interior Type`, `Border 1 Type`, `Border 2 Type` under both mullion headings. The wall: `Justification`, `Angle`, `Offset` under both grids. **Write down every name that is NOT there twice** | - (a record) |
| AP6 | *"List the parameters on Walls named Spacing."* | the curtain wall's TYPE row | `sameNameOnOneElement` 2, the name called ambiguous | 1 - then AP7 and AP8 need another name from AP5 |
| AP7 | Select the curtain wall: *"Duplicate this wall's type as AP Test CW."* - **Keep**; *"Set Spacing to 1500 on type AP Test CW."*; then Edit Type on AP Test CW | the answer; both Spacings | `ambiguous` holds the type, `written` 0, BOTH Spacings unchanged | `written` 1, one Spacing changed - the defect |
| AP8 | AP7's refusal is `write-element-parameters`' case. For the other live cards, on AP Test CW (numbers) or [P8](group-p.md)'s arrangement (text, a shared text parameter with a built-in's name): `copy-parameter-value` - *"Copy Spacing from AP Test CW to <another curtain wall type>."*; `color-by-parameter` - *"Colour the curtain walls in this view by Spacing."*; `edit-text-values`, `renumber-sequential` and `assign-location-data` - their own sentence on the P8 name. Every one **Discard** | each answer | each lands the element in `ambiguous` (or the card's own count of names carried twice), both parameters as they were | a value written to, or read from, one of the two |
| AP9 | Manage > Design Options: one option set, one option, made active from the status bar. *"Draw one Generic - 200mm wall on Level 1 from 0,20000 to 5000,20000, 3000 high."* - **Keep**; read its Design Option in Properties; then Ctrl+Z | Properties > Design Option | **Record where it landed.** The main model, or the option - if the option, that is a new row, not a note | - (a record) |
| AP10 | A NEW empty project. In one chat: *"a two-storey box 12000 by 8000 on levels at 0, 3000 and 6000; walls Generic - 200mm; one wall across each floor at 6000; a 300 slab on each floor; a room either side of it; ceilings at 2700; and a hip roof at 25 degrees"* - **Keep** each step | the skill's last count | 3 levels; 10 walls; 2 slabs; 4 rooms, none unenclosed; 4 ceilings; 1 roof; 96000 mm of wall on centrelines. **Record every place it strays from the skill's order** | a count that differs |
| AP11 | Arrange as the row says (Fire Rating in a link; Space Type and Angle in the host). Then each reader in `READERS` of `tests/test_same_name_guard.py` on its own 5b-203 case in its `tests/cases.yaml`, `includeLinks` true where it takes it | each answer | doubled Fire Rating reads `NOT READ - N parameters share that name`; doubled Space Type or Angle null with a finding naming the element; the two selects count it in `ambiguous` and match nothing | **a value read from either parameter** |

**Not in this group, because not built:** everything in [31 research](../31-research.md) §5.

### Run on Revit 2024, 2026-12-27

Cards from main `dba1e2284`, on a new scratch model that was not saved as proof of anything; not workshared. Run by the session that had Revit open and
reported to the one that wrote this page, which had none. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| AP2 | **Part, PASS.** Hip and gable at 30. Pitch 0, pitch 100, *mansard* and a wall: each REFUSED | a roof drawn by hand; a side in two pieces; a square; an extrusion roof; the second route |
| AP4 | **PASS.** `CREATE_FLOOR` with a roof type, `{3D}` in front: asked 5000 x 4000 on Level 2, measured 5000 x 4000, base at 3600 mm | - |

Nothing here signs or promotes anything.

### Later run on Revit 2024, 2026-12-27 (evening)

Cards from main `dba1e2284`, on a scratch project. No proof: nothing is signed or promoted.

| ID | Result | Left |
|---|---|---|
| AP4 | **PASS** on what it settles. `create-floor` v6 (DRAFT) with `floorType` *Basic Roof: Generic - 300mm* (the row names 400mm), the default `{3D}` view in front, on L2: measured back 5000 x 4000 mm, base 3600 mm, the level's own height; kept. A plan in front gave the same. **A footprint roof does not need a plan view open** | - |
| AP7 | **PASS**, on `7e257f02e`. `Spacing` on a duplicated curtain wall type: ambiguous, both names given, 0 written | - |

