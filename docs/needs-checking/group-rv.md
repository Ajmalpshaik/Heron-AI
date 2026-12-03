# Needs checking — Group RV

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group RV - CREATE_FLOOR structural, CREATE_PLAN_VIEW structural plan, SET_MEP_INSULATION on fittings, accessories and flex: three PROVEN cards widened on the owner's word (#919) - DRAFT until run (2026-12-03)

**Tracked as GitHub issue [#1689](https://github.com/Ajmalpshaik/Heron-AI/issues/1689) since 2026-12-03** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** the owner's answer on issue [#919](https://github.com/Ajmalpshaik/Heron-AI/issues/919), 2026-12-03 -
*"accept every recommendation in the 'Recommendation for Ajmal (Q2)' comment above, as written"* - for rows
[5b-1529](../fragment-issues/section-5b-rows-1526-1550.md), [5b-1532](../fragment-issues/section-5b-rows-1526-1550.md)
and [5b-1530](../fragment-issues/section-5b-rows-1526-1550.md). Built in a cloud container with no Revit (session B6):
[`create-floor`](../../brain/fragments/create-floor/fragment.yaml) version 5 takes an optional `structural`;
[`create-plan-view`](../../brain/fragments/create-plan-view/fragment.yaml) version 2 takes the plan kind
"structural"; [`set-mep-insulation`](../../brain/fragments/set-mep-insulation/fragment.yaml) version 2 insulates
duct and pipe fittings, accessories and flex runs. Each was PROVEN, each changed its C#, so each is DRAFT with its
old proof kept as the record and a `proof-held:` naming the checks below. All three compile for Revit 2020 to 2027
(`tools/check-fragments-compile.py`, 2026-12-03). **Nothing here has run in Revit.**

**Where:** the owner's Windows PC, the add-in from `main` once the pull request for #919 part A merges
(`python tools/heron-ready.py`). A **scratch copy** of a model - never a job model. Every run rolled back unless the
owner chooses Keep. Write down the release, the model and the route (chat or command line) beside each result.

| ID | Do this | Pass looks like |
|---|---|---|
| ~~**RV1**~~ | `CREATE_FLOOR` version 5, Revit 2024 AND Revit 2020: boundary "0,0,0; 10000,0,0; 10000,6000,0; 0,6000,0", Level 1, "Floor: Generic 150mm" (or the model's own floor type), **structural true** | One floor; its **Structural** box in Properties ticked; the finding *"It is STRUCTURAL - its Structural box reads ticked"*; the floor flat, at the level. 2024 runs the seven-argument `Floor.Create`, 2020 `NewFloor` with the flag. **FAIL:** a floor with the box not ticked (the finding then says *"ASKED FOR and ... reads NOT ticked"*), or a missing-method error **RUN 2026-12-04 night - PASSED on both releases (rolled back; Structural box in Properties NOT looked at, read from the card's own read-back).** Add-in 0.4.0.0 built from main 0e055742 (the card's C# compiles live from this branch). **Revit 2024** (build 24.3.60.12, session 14440), scratch *Project1* (metric template, unsaved), level L1, "Concrete 150mm" (the template has no "Generic 150mm"), structural true: `created` 1, findings *"Floor created on 'L1' using the Revit 2022 and later call. It is a slab and nothing has been cut through it"* and *"It is STRUCTURAL - its Structural box reads ticked"*. **Revit 2020** (session 17256), scratch *Night Rig 1126*, Level 1, "Floor: STB 20.0" (the short name is also a wall type's, and was refused as ambiguous): `created` 1, *"... using the pre-2022 call ..."* and the same STRUCTURAL sentence. `create-floor` v5 signed on the Revit 2024 run with RV2 (a) as its negative (run record `brain/proof-drafts/runs/create-floor.json`) as Ajmal PS on his standing word *"If it is proven, you can sign it"* (2026-12-03); still DRAFT, and its `proof-held:` (which still describes version 4's proof) is his to take off when he promotes it (RV7). |
| ~~**RV2**~~ | *Negative.* (a) The same boundary with a roof type ("Basic Roof: Generic - 400mm") and structural true. (b) The RV1 floor with structural left out | (a) Nothing created; finding *"... is a roof type, and structural is a floor's setting ... Nothing was created"*. (b) A floor with the Structural box **not** ticked and the findings word for word as version 4's. **FAIL:** (a) a roof made; (b) the box ticked, or a structural sentence **RUN 2026-12-04 night - PASSED on both releases (rolled back).** (a) Revit 2024 *Project1* "Generic - 225mm" and Revit 2020 *Night Rig 1126* "Generic - 400mm", structural true: `created` (null), finding *"'Basic Roof: Generic - 225mm' is a roof type, and structural is a floor's setting ..."*. (b) Structural left out, both releases: `created` 1, one finding only - *"Floor created on 'L1' using the Revit 2022 and later call. It is a slab and nothing has been cut through it"* (2024) and *"... 'Level 1' using the pre-2022 call ..."* (2020); no structural sentence, and the plain-floor sentence is unchanged in the C# since version 4 (`git diff 80bf65490^ 80bf65490`). The box itself not looked at. |
| **RV3** | `CREATE_PLAN_VIEW` version 2, any release: a level, planKind **"structural"**, in a model whose template has a Structural Plan view type (a structural template does) | A new plan under **Structural Plans** in the Project Browser for that level; refused (null). **FAIL:** a floor plan made instead, or a refusal |
| **RV4** | *Negative.* (a) planKind "structural" in a model whose template has **no** Structural Plan view type (View > Plan Views: write down whether Structural Plan is offered). (b) planKind "zzznosuchkind" | (a) Nothing created; refused *"this project's template carries no structural plan view type, so there is nothing to create one from"*. (b) Nothing created; refused *"say which plan - a floor plan, a reflected ceiling plan or a structural plan ..."*. **FAIL:** a floor plan made in place of a structural one |
| **RV5** | `SET_MEP_INSULATION` version 2, Revit 2024: select a duct run with its fittings (elbows, a tee), one duct accessory (a damper), one flex duct; a duct insulation type, thicknessMm 50. Then a pipe run with its fittings and one valve, a pipe insulation type, 25 | Every fitting and accessory insulated - seen in a section; `insulated` counts them, `refused` holds none of them, the first finding *"Of the N insulated: F fitting(s), A accessory(ies), X flex run(s)"*. **The flex duct: write down which** - insulated, or in `refused` with a finding giving Revit's own reason. The API reference names a fitting or accessory as a host and does not name a flex run. **FAIL:** a fitting or accessory in `refused` |
| **RV6** | *Negative.* One duct fitting and one piece of mechanical equipment, a **pipe** insulation type, 25 | `insulated` 0; the fitting in `refused` with a finding *"... refused by Revit: ..."*; the equipment in `refused` with *"... insulation goes on a duct, a pipe, their fittings, accessories or flex runs, and this is none of them"*. **FAIL:** anything insulated with the wrong side's type |
| **RV7** | Once RV1 to RV6 pass: a proof for each card - RV1 positive and RV2 negative for `create-floor`, RV3 and RV4 for `create-plan-view`, RV5 and RV6 for `set-mep-insulation` - signed by the owner; take off each card's `proof-held:` and promote it | The three cards PROVEN again, at versions 5, 2 and 2 |

**Not asked here:** Revit 2021 to 2023 and 2025 to 2027 (each compiles; none has run); a sloped structural floor
(the slope arrow is passed null - flat only); whether a structural floor changes how `SET_FLOOR_SPAN_DIRECTION` or
the reinforcement placers behave.
