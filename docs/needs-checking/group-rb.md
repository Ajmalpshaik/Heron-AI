# Needs checking — Group RB

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone. **The
> register's rules, and every group's place in it, are on that page.** A new row for this group goes in this
> file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads it back into the
> register for every tool that reads the register.

## Group RB - no office's name built into Heron: starter materials with no default prefix, and two material refusals and the view-filter refusals with a neutral example - PROVEN; still owed: the prefix and the refusal wording, RB3 to RB5 (2026-11-26)

**Tracked as GitHub issue [#1466](https://github.com/Ajmalpshaik/Heron-AI/issues/1466) since 2026-11-26** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**The owner's answer, 2026-12-03 ([row 5b-2096](../fragment-issues/row-5b-2096.md), issue [#1546](https://github.com/Ajmalpshaik/Heron-AI/issues/1546)): a later proof counts only for the cases it really ran.** Here: `create-starter-materials`, `set-material-appearance`, `set-material-properties` and `set-view-filter-categories` stay PROVEN on their later proofs, and each proof counts only for the cases it ran: the R9 strike of RB1 and RB2 below stands, and **RB3 to RB5 (the prefix and the refusal wording) are still wanted as written**; issue #1466 stays open for them. The stale `proof-held:` key on `create-starter-materials` came off the card the same day ([row 5b-2095](../fragment-issues/row-5b-2095.md)). Until 2026-12-03 this heading read *"DRAFT until proved"*.

**Why:** [row 5b-2062](../fragment-issues/row-5b-2062.md). Heron is for every office, and the owner's company name
was a default and part of messages every modeller sees. Changed 2026-11-26 on the owner's word ("Yes, remove it"):
[`CREATE_STARTER_MATERIALS`](../../brain/fragments/create-starter-materials/fragment.yaml) version 5 has no name
prefix unless one is given; [`SET_MATERIAL_APPEARANCE`](../../brain/fragments/set-material-appearance/fragment.yaml)
and [`SET_MATERIAL_PROPERTIES`](../../brain/fragments/set-material-properties/fragment.yaml) version 4 and
[`SET_VIEW_FILTER_CATEGORIES`](../../brain/fragments/set-view-filter-categories/fragment.yaml) give `ABC` as their
example. The three were PROVEN; each is DRAFT until this group is run and signed (D-30).

**What is done and what is not.** Compiled for Revit 2020 to 2027. **Never run in Revit.**

**The model: scratch** - Revit 2020, a new project from the default metric template, every run rolled back.

**Matched to the recorded proofs, 2026-12-03 (R9, a cloud session with no Revit; issue #1466).** All four cards are PROVEN again at the versions this group names: `create-starter-materials` v5 (Ajmal PS, 2026-11-27, Night Rig 1126 with 21,448 elements, Revit 2020, rolled back), `set-material-appearance` v4 and `set-material-properties` v4 and `set-view-filter-categories` v3 (2026-11-26, Night Rig 1126, Revit 2020, rolled back) - every proof's fingerprint equals today's code. Night Rig 1126 is a scratch copy of the Revit 2020 MEP sample, not a new project from the metric template; it held neither *Glass Clear* nor *Pipe Copper* (`alreadyThere` 0), so nothing was left over to change what RB1 and RB2 ask. **Struck: RB1 and RB2.** RB3, RB4 and RB5 stay owed: the proofs' own refusals were other cases, and the message wording each one asks was never read.

| ID | Do this | Pass looks like |
|---|---|---|
| ~~**RB1**~~ | **Negative, first.** `CREATE_STARTER_MATERIALS` with `starterPick=none` | Nothing made, and no material name in the answer starts with an office prefix **Proof read 2026-12-03 (R9, a cloud session, no Revit; issue #1466) - PASSED.** Matched to the `create-starter-materials` v5 proof; nothing was run again. Negative `starterPick=none`, `namePrefix` left out: `createdMaterialIds` 0, `starterReport` empty, findings *0 starter material(s) made* - nothing made, and no material name anywhere in the answer, so none starts with an office prefix. Revit 2020, Night Rig 1126, rolled back. |
| ~~**RB2**~~ | `CREATE_STARTER_MATERIALS` with `starterPick=glass; copper`, `namePrefix` left out | Two materials, named exactly *Glass Clear* and *Pipe Copper* - no prefix **Proof read 2026-12-03 (R9, a cloud session, no Revit; issue #1466) - PASSED.** Matched to the same proof; nothing was run again. Positive, `namePrefix` not given: two materials made (ids 1021679 and 1021681), `starterReport` reading *Glass Clear: made* and *Pipe Copper: made* - exactly those names, no prefix. The record does not print the `starterPick` text it was given; it made exactly the glass and the copper starter. |
| **RB3** | The same with `namePrefix=XYZ_` | *XYZ_Glass Clear* and *XYZ_Pipe Copper* **Proof read 2026-12-03 (R9, a cloud session, no Revit; issue #1466) - STILL OWED.** In part only: the `set-material-appearance` and `set-material-properties` proofs first made *Glass Clear* with `namePrefix=N1126_` through this card (Revit 2020, Night Rig 1126) and read it back as *N1126_Glass Clear* - the prefix is put on. But that was an arrangement step, with another prefix and the glass starter only; `XYZ_` and the copper starter were not run. |
| **RB4** | `SET_MATERIAL_APPEARANCE` and `SET_MATERIAL_PROPERTIES`, each with no material named | Refused before anything changes; the example in the refusal reads `ABC_*` **Proof read 2026-12-03 (R9, a cloud session, no Revit; issue #1466) - STILL OWED.** `set-material-appearance` v4 (proof 2026-11-26): its negative named a look no asset has (`appearance=No Such Look`) and `set-material-properties` v4: a name no material matches (`N1126_Glas`) - both refused, nothing changed. Neither left the material name out, and neither refusal's example text was read: the `ABC_*` wording is unseen. |
| **RB5** | `SET_VIEW_FILTER_CATEGORIES` with an operator and no value | Refused; the example reads *"does not contain ABC"* **Proof read 2026-12-03 (R9, a cloud session, no Revit; issue #1466) - STILL OWED.** `set-view-filter-categories` v3 (proof 2026-11-26): its negative handed in a category the parameter cannot filter (Walls) and was left as it was. An operator with no value was not asked, so the *does not contain ABC* example is unseen. |
