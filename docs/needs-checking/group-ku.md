# Needs checking — Group KU

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone. **The
> register's rules, and every group's place in it, are on that page.** A new row for this group goes in
> this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads it back
> into the register for every tool that reads it, so a row here is seen exactly as it was seen there.

## Group KU - which voltages, distribution systems, load classifications and demand factors a model has: `REPORT_ELECTRICAL_SETTINGS` (2026-11-01)

**Tracked as GitHub issue [#1003](https://github.com/Ajmalpshaik/Heron-AI/issues/1003) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Matched to the recorded proofs, 2026-12-03 (session R4, a cloud session with no Revit; issue #1003).** Struck: KU2. Still owed: KU1, KU3, KU4, KU5. `report-electrical-settings` is PROVEN at version 2 (signed 2026-11-14, P1102 MEP, **Revit 2020**, session 26612). Each item below was read against the proof block on its card as `main` holds it; nothing was run again and nothing was signed. An item is struck only where a recorded run on a named model ran its own case, positive and negative, on the release it asks.

Asked for in the modeller's words: *"what voltages and distribution systems are set up in this model"* and
*"list the load classifications and demand factors"* - Revit's Manage > MEP Settings > Electrical Settings
(Voltage Definitions, Distribution Systems, Wiring Types), Load Classifications and Demand Factors. No card
read them: a grep of `brain/fragments` that day for `ElectricalSetting`, `VoltageType`,
`DistributionSysType` and `ElectricalDemandFactorDefinition` found nothing. `SET_FAMILY_CONNECTOR_ROLES`
picks a load classification for a family connector, `REPORT_PANEL_CIRCUITS` reads circuits and panel
loads, `CREATE_WIRES` picks a wire type - look-alikes, none reads the settings.

| What | Where | What it does |
|---|---|---|
| `REPORT_ELECTRICAL_SETTINGS` (READ) | [`brain/fragments/report-electrical-settings`](../../brain/fragments/report-electrical-settings/fragment.yaml) | Lists the **voltage types** (actual, minimum and maximum volts, in use), the **distribution systems** (1- or 3-phase, wye or delta, wires, line-to-line and line-to-ground voltages), the **wire types** (material, temperature rating, insulation, maximum size, neutral), the **load classifications** with the demand factor each uses, and the **demand factors** with their rule and steps in kVA or quantity and percent (`report`, five counts, `names`). `show` picks lists, `nameContains` narrows them; a word that is not a list is named, never guessed. Opens no transaction |

**Widened 2026-11-02** with a sixth list, `show` **templates** - the panel schedule templates, beside
`SET_PANEL_SCHEDULE_TEMPLATE` - and a seventh, `show` **naming** - the circuit naming schemes, Revit 2021 on,
beside `SET_CIRCUIT_NAMING_SCHEME`. Their rows are [Group LH](group-lh.md)'s (LH5) and
[Group LI](group-li.md)'s (LI5); the rows below are unchanged.

**The read half of a set** - every question about these settings is answered here, so none reaches
`ADD_ELECTRICAL_DISTRIBUTION` ([Group KV](group-kv.md)) or `ADD_LOAD_CLASSIFICATION`
([Group KW](group-kw.md)).

**What is done and what is not.** It compiles for all eight releases, 2020 to 2027
(`tools/check-fragments-compile.py`, 2026-11-01, a Linux container). Read off the shipped assemblies of all
eight with `tools/api-surface --members`: every member it calls is present 2020-2027 with the same
signature, except `ElectricalLoadClassification.Abbreviation` (2021 on, `#if !REVIT2020`) and `WireType`'s
material, insulation and temperature rating (objects to 2025, `ElementId`s from 2026) and `MaxSize` (a
`WireSize` to 2025, a string from 2026), each behind `#if REVIT2026_OR_GREATER`. **Nothing here has run in
Revit.** The card is DRAFT. **Two things only Revit can settle:** that a demand factor's `Factor` is a
fraction (0.8 shown as 80%), and that an open-ended step's upper end reads back as a very large number
(shown "and over") - KU3 checks both against the dialog.

**Routing.** Measured through `heron_retrieve.find` on three fresh scratch stores - the tree at `5ab0068` without the three electrical settings cards, with `REPORT_ELECTRICAL_SETTINGS` alone, and with all three - `model` backend, re-ranker absent, no Revit filter and Revit 2020, 2024 and 2025, over every declared utterance and routing-table sentence in the library (4,338 with eleven probes), with and without the host's question flag. *"what voltages and distribution systems are set up in this model"* and *"list the load classifications and demand factors"* reach this card with and without the flag (`READ_MEP_SYSTEM` and `REPORT_PANEL_CIRCUITS` before), and so do the probes *"what voltage types are in this model"*, *"what distribution systems do we have"*, *"what wire types are set up"* and *"show me the electrical settings"*. Without the flag two sentences moved, neither from a card that claims it, both written in the card: *"put it back"*, claimed by `SHOW_ELEMENTS` and reaching it on neither tree, from `PLACE_FAMILY_INSTANCES` to `RESET_GRAPHIC_OVERRIDES` - write to write, the flip [row 5b-1375](../fragment-issues/section-5b-rows-1351-1375.md) (OPEN) records; and *"model the ground from these levels"*, `CREATE_TOPOSOLID`'s own words, which still reaches it by identity on 2024 and later and, behind the 2020 wall where no card makes a toposolid, went from `REMOVE_MASS_FLOORS` (a write) to this read. With the flag every sentence that moved now reaches a read - from a read, but for *"draw wires between these sockets"* (`PLAN_CONNECTION_ORDER`, ANALYZE, before) and *"we installed a new Revit and the content is on the old one"* (`OPEN_FAMILY_FOR_EDITING`, EXECUTE, before). **Still reaching a write without the flag:** the probe *"which demand factor does the lighting load classification use"* reaches `ADD_LOAD_CLASSIFICATION` - nobody's words, so not declared; with the flag it reaches this read. `tools/check-routing.py` on a scratch store: no question answered by a write; *CLAIMED IN A ROUTING TABLE AND NOT REACHED* 71 before and after, the same rows.

**The model - a scratch project new from Revit's metric ELECTRICAL template in Revit 2020**, never a
working model. Nothing below changes the model. The job file is
[`tools/jobs/report-electrical-settings-ku-2026-11-01.yaml`](../../tools/jobs/report-electrical-settings-ku-2026-11-01.yaml)
(`--dry-run` reads it back and sends nothing). Every line below with `HERON_CLIENT_ID=heron-pc`,
`--session <process id>` when two Revits are connected, and `< /dev/null`.

| # | Run | Look for |
|---|---|---|
| **KU1** | *Arrange.* A new project from the metric electrical template (Systems template where there is none), saved as `electrical-settings-ku` under `%TEMP%\heron-work`. Open Manage > MEP Settings > Electrical Settings, Load Classifications and Demand Factors and write down every name and value | The lists the template ships **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #1003) - still owed.** The arrangement; nothing recorded. |
| ~~**KU2**~~ | *The D-30 positive, and its negative - THE NEGATIVE FIRST.* The job file | Negative, voltages narrowed to **ZZNOTASETTING**: `voltageTypes` 0, findings *Nothing in the lists read has a name containing "ZZNOTASETTING"*. Positive, `show` voltages: every voltage type KU1 wrote down with its actual, minimum and maximum volts; the other four counts 0 **PASSED - matched 2026-12-03 (R4, a cloud session, no Revit; issue #1003) to a recorded run; nothing was run again.** Version 2's proof (2026-11-14, P1102 MEP, Revit 2020, rolled back): positive read 5 voltages with minimum and maximum (and 3 distribution systems); negative `nameContains=ZZZ`, `show=voltages` - *Nothing in the lists read has a name containing "ZZZ"*, `Voltages (0): none`. The card was widened for the naming list before it was signed, so this is its current version. |
| **KU3** | *The second route.* The card with `show` and `nameContains` left out | Every list as KU1 wrote it down - each distribution system's phase, wires and voltages, each load classification's demand factor, each demand factor's rule and percentages **as percentages** (80%, not 0.8%) and kVA (not 10,000 kVA) **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #1003) - still owed.** The proof's positive did not leave `show` out, and no percentage or kVA read is recorded. |
| **KU4** | *A list word that is not one.* `show` "panels" | findings name "panels" as not one of the lists; every count 0 **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #1003) - still owed.** No recorded run with `show` *panels*. |
| **KU5** | *Revit 2026 or 2027.* KU1 to KU3 again on a project from that release's template | The same answers; the wire types' material, insulation and temperature rating names read through the 2026 `ElementId` branch, not "none" **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #1003) - still owed.** Needs a Revit 2026 or 2027 project. Nothing recorded. |

### Ready to run (2026-12-09)

Written by J14 in a cloud session with no Revit - nothing below has run. `report-electrical-settings` is PROVEN on Revit 2020, so the 2020 job file says ALREADY; the 2020 checks are single commands. Every command with `HERON_CLIENT_ID=heron-pc` set, `--session <pid>` when two Revits are open. Model: `electrical-settings-ku`, Revit 2020.

| # | Do | Pass | Fail |
|---|---|---|---|
| KU1 | By hand: new project from the metric Electrical template, save as `electrical-settings-ku` under `%TEMP%\heron-work`. Manage > MEP Settings > Electrical Settings, Load Classifications, Demand Factors: write every name and value down | A written list to compare against | - |
| KU3 | `python mcp/client/heron_bridge_client.py fragment report-electrical-settings` (nothing set). Then open Demand Factors and compare | Every list as KU1 wrote it; percentages read 80%, not 0.8%; kVA read 10 kVA, not 10,000 | A list missing, or a percent/kVA off by 100 or 1000 - record it, new row |
| KU4 | `python mcp/client/heron_bridge_client.py fragment report-electrical-settings --set show=panels` | Findings name "panels" as not one of the lists; every count 0 | Any list read, or a guess at what "panels" meant |
| KU5 | Revit 2026 or 2027 only: `python tools/batch-prove.py tools/jobs/j14-ku-kv-kw-lh-li-electrical-settings-release2026-2026-12-09.yaml --release 2026 --session <pid>` (dry-run first) | Job `report-electrical-settings` PASS; wire type material, insulation and rating names read, not "none" | NEG NOT EMPTY, or the wire type names read "none" |
