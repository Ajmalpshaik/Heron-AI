# Needs checking — Group QG

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone. **The
> register's rules, and every group's place in it, are on that page.** A new row for this group goes in
> this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads it back
> into the register for every tool that reads it, so a row here is seen exactly as it was seen there.

## Group QG - Automatically Embed: REPORT_CURTAIN_WALL_TYPE version 2 reads it, SET_CURTAIN_WALL_EMBED ticks it - DRAFT until proved (2026-11-24)

**Tracked as GitHub issue [#1349](https://github.com/Ajmalpshaik/Heron-AI/issues/1349) since 2026-11-24** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**LOCAL work - it needs Revit on the owner's PC.** A cloud session cannot run any of it.

**Why:** [row 5b-2008](../fragment-issues/row-5b-2008.md), issue [#1012](https://github.com/Ajmalpshaik/Heron-AI/issues/1012).
A plain question - *"is automatically embed on for this curtain wall"* - ranked the write `SET_CURTAIN_WALL_EMBED`
first on every routing backend, because no read card held the words. The owner chose option (a) on 2026-11-24: widen
the read. Two cards, written in a cloud session:

| Card | What it does in Revit words |
|---|---|
| [`report-curtain-wall-type`](../../brain/fragments/report-curtain-wall-type/fragment.yaml) (FRG-ELE-074, READ, **version 2**) | a curtain wall type's grid and mullions as before, **and** its *Automatically Embed* box and *Join Condition* (Type Properties > Construction) - read, never changed. Version 1 was PROVEN on 2026-10-18; its C# changed, so it is DRAFT again (D-30) |
| [`set-curtain-wall-embed`](../../brain/fragments/set-curtain-wall-embed/fragment.yaml) (FRG-ELE-176, MODIFY, version 1) | *Automatically Embed* ticked or not on the picked curtain wall's type, and which walls it cuts read back. Was rows QB10 and QB11 of [Group QB](group-qb.md) until it was held back on row 5b-2008 |

**What is done and what is not.** `ALLOW_AUTO_EMBED`, `AUTO_JOIN_CONDITION_WALL` and `AUTO_JOIN_CONDITION` were read
off all eight releases' reference assemblies with `tools/api-surface --members BuiltInParameter` on 2026-11-24 - all
three on 2020 to 2027; `RevitAPI.xml` (2024) labels the first *"Automatically Embed"* and **both** others *"Join
Condition"*. Both cards compile for 2020 to 2027 (`tools/check-fragments-compile.py`, cloud container, 2026-11-24).
Routing measured main against the branch on all four backends (the pull request has the numbers). **Not tested in
Revit.** `revit_change` refuses the write until its rows below are signed.

**What the run must show (it was assumed, not measured):**
- which of the two *Join Condition* ids a curtain wall TYPE carries - the read asks `AUTO_JOIN_CONDITION_WALL` first and names the id that answered;
- whether ticking *Automatically Embed* embeds a curtain wall **already drawn**, or only walls drawn after.

**The model: a scratch copy, never the working model** - "Heron QG Embed", a new project from the default
architectural template (metric), saved under `%TEMP%\heron-work\qg`. Arranged by hand: a basic wall *Generic -
200mm*, 9000 mm long, 3000 mm high, on Level 1; `DUPLICATE_TYPE` of *Curtain Wall: Curtain Wall* named *HERON QG
Embed*, its *Automatically Embed* UNTICKED; one 3000 x 2000 curtain wall of it drawn by hand on the basic wall's
line. Write down the type's *Automatically Embed* and *Join Condition* from Type Properties before the run. Revit
2020 first, then 2024. Each card's `tests/cases.yaml` has every case in full.

| ID | Do this | Pass looks like |
|---|---|---|
| **QG1** | `REPORT_CURTAIN_WALL_TYPE` on *HERON QG Embed* (box unticked) | `automaticallyEmbed` *"no"*; `joinCondition` the words Type Properties shows, Revit's value and the id that answered - RECORD the id; grid and mullion settings as Type Properties shows them **Proof read 2026-12-03 (R7, a cloud session, no Revit) - still owed, one question answered.** `report-curtain-wall-type` is PROVEN at version 2 (signed 2026-11-24 by Ajmal PS, commit 02d6ab27): Revit 2024, *Night Rig 1124*, session 26904. It read *Curtain Wall: Storefront*, which has the box TICKED: `automaticallyEmbed yes`, `joinCondition` *'Vertical Grid Continuous' (Revit's value 1, read by AUTO_JOIN_CONDITION_WALL)* - so the id that answered on Revit 2024 is `AUTO_JOIN_CONDITION_WALL` (this item's RECORD). Not covered: the UNTICKED type this item reads (*"no"*), and Revit 2020. |
| **QG2** | *Negative.* `REPORT_CURTAIN_WALL_TYPE` on *Basic Wall: Generic - 200mm* | Refused as version 1 refused it; `automaticallyEmbed` and `joinCondition` empty **Proof read 2026-12-03 (R7, a cloud session, no Revit) - still owed, answered on Revit 2024 only.** `report-curtain-wall-type` is PROVEN at version 2 (signed 2026-11-24 by Ajmal PS, commit 02d6ab27): Revit 2024, *Night Rig 1124*, session 26904. Its negative is this item's own input, `curtainWallType=Generic - 200mm`: refused *'Basic Wall: Generic - 200mm' is a basic wall type, not a curtain wall type - it has no curtain grid or mullions to read ...*, `automaticallyEmbed` and `joinCondition` empty. Not struck only because the group asks for Revit 2020 first and the proof is a Revit 2024 run; the same input on 2020, in QG1's sitting, closes it. |
| **QG3** | Version 1's own proof cases again - *Curtain Wall: Storefront* | Every grid and mullion setting as version 1 read it on 2026-10-18; `settings` ends with a *"construction:"* part **Proof read 2026-12-03 (R7, a cloud session, no Revit) - still owed, mostly answered.** `report-curtain-wall-type` is PROVEN at version 2 (signed 2026-11-24 by Ajmal PS, commit 02d6ab27): Revit 2024, *Night Rig 1124*, session 26904. It read *Curtain Wall: Storefront* (the case version 1 was proved on): vertical grid *Maximum Spacing 1524.0 mm*, horizontal *Fixed Distance 2400.0 mm*, six mullion positions all *Rectangular Mullion: 50 x 150mm*, and `settings` ends with the *construction:* part (*automatically embed yes; join condition 'Vertical Grid Continuous'*). Not done: the comparison with what version 1 read on 2026-10-18, which this checkout does not hold, and Revit 2020. |
| **QG4** | *Routing, on the PC (`model`, re-pointed 2026-11-26: this row asked for `model+rerank`, and [D-201](../decisions/D-201.md) removed the re-ranker):* `heron_lookup` *"is automatically embed on for this curtain wall"*, then `revit_read` it with the type named *(Re-pointed again 2026-11-26: [D-203](../decisions/D-203.md) removed `model` as well, so the PC ranks on `lexical`, the one search every PC and CI share - the run owed is on `lexical`, and its search half is the same answer in any checkout of the same commit.)* | `REPORT_CURTAIN_WALL_TYPE` first; the box still unticked in Type Properties afterwards. *"tick automatically embed on this curtain wall type"* still `SET_CURTAIN_WALL_EMBED` **Proof read 2026-12-03 (R7, a cloud session, no Revit) - still owed, the search half is answered, the run half is not.** The search half was measured here: `python tools/score-routing.py --sentences <a two-sentence set> --backend lexical --revit 2024` and `--revit 2026`, origin/main `e6d56b1d`, 760 fragments, 2026-12-03 (D-203: the one built-in search is the same answer in any checkout of the same commit). *"is automatically embed on for this curtain wall"* -> `REPORT_CURTAIN_WALL_TYPE` first, and *"tick automatically embed on this curtain wall type"* -> `SET_CURTAIN_WALL_EMBED` first, on both releases (2 of 2 each). Still owed: `revit_read` on the type, and the box still unticked in Type Properties afterwards. |
| **QG5** | `SET_CURTAIN_WALL_EMBED` yes, the *HERON QG Embed* wall selected | `typesChanged 1`, the box reads ticked (QG1's read again says *"yes"*); RECORD whether it now cuts the basic wall or only a wall drawn after **Proof read 2026-12-03 (R7, a cloud session, no Revit) - still owed, the proved direction is the other one.** `set-curtain-wall-embed` is PROVEN at version 1 (signed 2026-11-26 by Ajmal PS, commit fcc95933): Revit 2020, *Night Rig 1126* (21,448 elements), session 50628, rolled back. Its positive turned the box OFF (`embed=no`, `typesChanged 1`, read back *'Curtain Wall: Standard' now off - 34 wall(s) of this type in the model*) and said *curtain wall 1021514 cut no wall before, no wall now* - no basic wall was behind it, so whether ticking the box embeds an already-drawn wall, the ASSUMPTION, is unanswered. Not covered: `yes` on an unticked type, and the basic wall behind. |
| **QG6** | *Negative.* `SET_CURTAIN_WALL_EMBED` with the basic wall picked, and yes twice | Refused *"Nothing given is a curtain wall"*; the second `typesChanged 0`, *"already has Automatically Embed ticked"* **Proof read 2026-12-03 (R7, a cloud session, no Revit) - still owed, the first half is answered.** `set-curtain-wall-embed` is PROVEN at version 1 (signed 2026-11-26 by Ajmal PS, commit fcc95933): Revit 2020, *Night Rig 1126* (21,448 elements), session 50628, rolled back. Its negative picked a basic wall (`Basic Wall: MW 17.5`) and got *Nothing given is a curtain wall - 'MW 17.5' (id 1021528) is a basic wall, not a curtain wall - left alone ... Nothing was changed*, `typesChanged 0`. Not covered: *yes twice* - the second call `typesChanged 0`, *already has Automatically Embed ticked*. |

**Matched to the recorded proofs and to a routing run, 2026-12-03 (R7, a cloud session with no Revit; issue #1349).** Night 2026-11-24 (commit 02d6ab27) signed `report-curtain-wall-type` PROVEN at version 2 on Revit 2024, and night 2026-11-26 (commit fcc95933) signed `set-curtain-wall-embed` PROVEN at version 1 on Revit 2020; this file still calls both DRAFT. Each item was read against the proof block as `main` holds it. None is struck: each pass here needs this group's own *HERON QG Embed* type, a second call the proof never made, or Revit 2020 first, and the proofs ran other models. Where a proof answers part of an item, the item says which part. The routing half of QG4 was measured in this session and passes. Neither card has moved since it was signed.

**Closing:** each card goes to PROVEN only with its positive, its negative and a person's name (D-30) -
`report-curtain-wall-type` on QG1 to QG3, `set-curtain-wall-embed` on QG5 and QG6; its rows here are struck with the
release, model and date.
