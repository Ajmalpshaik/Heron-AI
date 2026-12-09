# Needs checking — Group MI

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone. **The
> register's rules, and every group's place in it, are on that page.** A new row for this group goes in
> this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads it back
> into the register for every tool that reads it, so a row here is seen exactly as it was seen there.

## Group MI - Electrical Settings > Wiring Types and the electrical analytical model - add a wire type by its material, rating and insulation, an area-based load type in W/m2 put on the selected spaces, and power distribution nodes connected to the node that feeds them: `ADD_WIRE_TYPE`, `ADD_AREA_BASED_LOAD`, `ADD_ELECTRICAL_ANALYTICAL_NODE` (2026-11-02)

**Tracked as GitHub issue [#1003](https://github.com/Ajmalpshaik/Heron-AI/issues/1003) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Matched to the recorded proofs, 2026-12-03 (session R4, a cloud session with no Revit; issue #1003).** Struck: MI1, MI4. Re-run on the card's current version: MI3 (`add-area-based-load` is DRAFT version 2). Still owed: MI2, MI5, MI6. Each item below was read against the proof block on its card as `main` holds it; nothing was run again and nothing was signed. An item is struck only where a recorded run on a named model ran its own case, positive and negative, on the release it asks.

Asked for in the modeller's words: *"add a wire type called XLPE 4C with copper conductor and 90 degree
insulation"*, *"what wire types are in this model"*, *"add an area-based load of 25 W/m2 for Office lighting"*,
*"assign area-based loads to these spaces"*, *"add a power distribution node for transformer TX-1"* and *"connect
the MDB node to the transformer node"* - Revit's Manage > MEP Settings > Electrical Settings > Wiring Types, and
Revit 2023's electrical analytical model (Analyze > Area Based Load, Power Distribution System). The question was
already answered: `REPORT_ELECTRICAL_SETTINGS` lists the wire types with their values, and declares the sentence now.
No card made any of the rest: a grep of every fragment that day for `AddWireType`, `AreaBasedLoad`,
`ElectricalLoadArea` and `ElectricalAnalyticalNode` found nothing, and `brain/heron_retrieve.py` sent the five
requests to `ADD_ELECTRICAL_DISTRIBUTION`, `SET_FAMILY_LIGHT_SOURCE`, `PLACE_ROOMS` and
`PLACE_STRUCTURAL_CONNECTIONS`. heron-duplicate-checker's method found look-alikes only - `CREATE_WIRES` draws wires
of a type the model has, `ADD_ELECTRICAL_DISTRIBUTION` adds voltages and distribution systems (a supply setting, not
a wire type or a node), `READ_SPACE_LOADS` reads heating and cooling loads, `CONNECT_INTO_MAIN` joins pipes and
ducts - so three new cards, all writes. The area-based load type and the loads share one card because the density
lives on the type; every upstream connection, node or load, is one contract on the node card.

| What | Where | What it does |
|---|---|---|
| `ADD_WIRE_TYPE` (MODIFY) | [`brain/fragments/add-wire-type`](../../brain/fragments/add-wire-type/fragment.yaml) | Adds **one wire type** - its name, conductor material, temperature rating and insulation, and optionally its max size - **each matched by its exact name, never guessed** (one not there is refused with **the names the model has**; one differing only in capitals is named). Insulation left out is the rating's only one, else refused with the list. The neutral multiplier, neutral required, neutral size and conduit are **copied from a wire type already there** (`basedOn`, or the first by name) and the report names which. A name already present is **skipped**. Made inside a SubTransaction: a value Revit refuses keeps nothing. Every wire type with its values **before and after** (`added`) |
| `ADD_AREA_BASED_LOAD` (MODIFY) | [`brain/fragments/add-area-based-load`](../../brain/fragments/add-area-based-load/fragment.yaml) | Makes an **area-based load type** with its **load density in W/m2** and load classification when none has that name (one already there is **never changed** - a different density is named); with **spaces selected**, puts the electrical load area inside each space in an **area-based load of that type on its level** - one per level and phase, added to when one of that name and type is there, skipped when it is of another type. A level with **no load areas** has them made by Revit, the whole level, and says so; a space with no load area inside it on a level that has some is refused. Types and loads with densities, load areas and W and VA **before and after** (`typesAdded`, `loadsAdded`, `areasAssigned`). Revit 2023 on |
| `ADD_ELECTRICAL_ANALYTICAL_NODE` (MODIFY) | [`brain/fragments/add-electrical-analytical-node`](../../brain/fragments/add-electrical-analytical-node/fragment.yaml) | Adds **one node** - power source, bus, transformer, transfer switch or equipment load - by name, and/or **connects a node or an area-based load to the node upstream** that feeds it, both ends **by exact name** (one not there lists the nodes with their kinds). A name already present is skipped; a node already fed from **another** node is refused - **Heron never disconnects** - a transfer switch's second source left to Revit's own check. Every node with its kind, what feeds it, what it feeds and its total load **before and after** (`added`, `connected`). Revit 2023 on; an area-based load is connected from 2024 |

**What is done and what is not.** `ADD_WIRE_TYPE` compiles for all eight releases, 2020 to 2027, the other two
for 2023 to 2027, the releases they claim (`tools/check-fragments-compile.py`, 2026-11-02, a Linux container).
Read off the shipped assemblies with `tools/api-surface --members`: `ElectricalSetting.AddWireType` and the
`WireMaterialType` / `TemperatureRatingType` / `InsulationType` / `WireSize` objects are **2020 to 2026, obsolete in
2026 and gone in 2027**, so from 2026 (`#if REVIT2026_OR_GREATER`) the wire type is `WireType.Duplicate` of the base
with `ConductorMaterial`, `TemperatureRating` and `InsulationMaterial` ids and a size name; `AreaBasedLoadType`,
`Zone.CreateAreaBasedLoad`, `AreaBasedLoadData`, `ElectricalLoadAreaData` and `ElectricalAnalyticalNode` are **2023
on**, and `AreaBasedLoadData.ConnectToUpstreamNode` **2024 on** (`#if REVIT2024_OR_GREATER`). **Nothing here has
run in Revit.** All three cards are DRAFT. **Only Revit can settle**: the exact names the templates give the
materials, ratings and insulations; whether Revit 2026 takes a rating and an insulation that belonged to another
material before the upgrade; that `LoadDensity` is the electrical power density W/m2 is read in, and which quantity
a node's `TotalLoad` holds; whether a load area made by Revit for a level has its location point inside the space it
fills; and whether a node already fed accepts a second source anywhere but a transfer switch. MI2 to MI5 RECORD each.

**Routing.** Measured through `heron_retrieve.find` on fresh scratch stores of the tree at `d7acd42` and of this
change (`model` backend; no Revit filter, 2024 and 2020; with and without the host's question flag), over every
declared utterance and routing-table sentence of every live card (4,486 sentences). Without the flag the five
requests reach these cards; with it a read. *"what wire types are in this model"* reaches `REPORT_ELECTRICAL_SETTINGS`
with and without the flag, before and after. *"what latitude is the site set to"*, claimed by `REPORT_LOCATION`'s
routing table, moved without the flag from that read to `SET_PROJECT_LOCATION`, an Admin write, and is declared on
`REPORT_LOCATION`, outside `impl/`, fingerprint unchanged -
[row 5b-1438](../fragment-issues/section-5b-rows-1426-1450.md), FIXED. With the flag seven write sentences moved from
one read to another, and *"put it back"* flipped write to write again ([row 5b-1375](../fragment-issues/section-5b-rows-1351-1375.md),
OPEN) - recorded there, not tuned. `tests/test_routing_phrases.py` fails exactly its known seven.

**The model - `electrical-mi`**, a scratch project from Revit's metric Electrical template on **Revit 2024**,
saved under `%TEMP%\heron-work`, never a working model. Every write here is ROLLED BACK unless the modeller keeps
it. The job file is
[`tools/jobs/electrical-wire-type-area-load-nodes-mi-2026-11-02.yaml`](../../tools/jobs/electrical-wire-type-area-load-nodes-mi-2026-11-02.yaml)
(`--dry-run` reads it back and sends nothing). Every line below with `HERON_CLIENT_ID=heron-pc`,
`--session <process id>` when two Revits are connected, and `< /dev/null`.

| # | Run | Look for |
|---|---|---|
| ~~**MI1**~~ | *Arrange.* `electrical-mi`: on Level 1, four walls making two rooms and a space in each (Analyze > Space); Level 2 empty. Open Electrical Settings > Wiring Types and Wire Sizes and write every wire type and the exact material, temperature rating and insulation names **into the job file**; note the Area Based Load Types and the Power Distribution System the template has (most have none). Save | The wire types and names as the dialog shows them **PASSED - matched 2026-12-03 (R4, a cloud session, no Revit; issue #1003) to a recorded run; nothing was run again.** The arrangement was made on 2026-11-14 night, Revit 2024 (session 3592), scratch *electrical-mi* (run record below): two bounded spaces, the template's wire types *THWN* and *XHHW* and its two area-based load types written down, no node. |
| **MI2** | *Wire type - D-30 positive and negative, THE NEGATIVE FIRST.* The job file's first job, `--write`, rolled back; then by hand: material `copper` (lower case); temperatureRating `90`; insulation left out where the rating has several | Negative: added 0, skipped, the list unchanged. Positive: the new row in Wiring Types with **those** values and the neutral and conduit of the wire type named; lower case named *differs only in capitals*; `90` lists the ratings; no insulation lists them - nothing added in any. **RECORD the template's names** **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #1003) - still owed.** `add-wire-type` is PROVEN at version 1 (signed 2026-11-13, P1102 MEP, **Revit 2020**): a new wire type made, `added 1`; negative, an unknown material, `added 0`; both rolled back. This item asks **Revit 2024** and three by-hand negatives (lower-case `copper`, rating `90`, no insulation) that no proof ran, so it is not struck. The 2024 template's names are recorded in the run record below. |
| **MI3** | *Area-based load - D-30 positive and negative, THE NEGATIVE FIRST.* The job file's second job, `--write`, rolled back; then by hand: nothing selected, `Office lighting` at 25 kept, then asked again at 40 | Negative, the walls: no load and no load area assigned. Positive: the type at **25 W/m2 in the type's properties - not 2.3 and not 269** - Revit's load areas made on Level 1, one area-based load holding both, its load 25 x the two areas in W; at 40 *already here at 25 W/m2 - left as it is*. **RECORD whether each load area sits inside its space** **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #1003) - RE-RUN ON THE CARD'S CURRENT VERSION.** The card is DRAFT at version 2 (since 2026-11-16, row 5b-1659) and has no proof. As written, the arrangement - walls and spaces - can never give the card a positive on Revit 2024: Revit makes load areas only inside regions closed by *Area Based Load Boundary* lines. Draw those first, then run this item on version 2. |
| ~~**MI4**~~ | *Node - D-30 positive and negative, THE NEGATIVE FIRST.* The job file's third job, `--write`, rolled back | Negative, `switchboard`: nothing added, the kinds named. Positive: TX-1 a transformer in the Power Distribution System view **PASSED - matched 2026-12-03 (R4, a cloud session, no Revit; issue #1003) to a recorded run; nothing was run again.** The run record below reads PASS: 2026-11-14 night, Revit 2024 (session 3592), *electrical-mi* - `added 1` for TX-1, negative `switchboard` `added 0`. `add-electrical-analytical-node` is PROVEN at version 1 on that run (signed 2026-11-15, commit 6c3c49d3). |
| **MI5** | *Connect, and never disconnect.* By hand with `validate --write`, kept in order and rolled back at the end: `Utility` power source; `TX-1` transformer upstream `Utility`; `MDB` bus upstream `TX-1`; `TX-1` upstream `MDB`; `MDB` upstream `the transformer node`; the area-based load from MI3 upstream `MDB` | TX-1 under Utility and MDB under TX-1 in the view; TX-1 to MDB *already fed from "Utility" - Heron never disconnects*; `the transformer node` lists the nodes; the area-based load under MDB. **RECORD the total load each node reads** **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #1003) - still owed.** `add-electrical-analytical-node` is PROVEN at version 1, but its proof is MI4's - one node added - and no connection was ever run. Connections need the nodes kept first, through `try-once`. |
| **MI6** | *The second route.* Revit's own Wiring Types Add, Area Based Load tools and Power Distribution System by hand on copies of the same saved file | The same wire type, type, load and connections as the reports gave; Undo takes each run back as one entry **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #1003) - still owed.** Revit's own dialogs, by hand. Nothing recorded. |

### Run record - 2026-11-14 night, Revit 2024 (session 3592), the owner asleep

**MI1 - arranged by Heron.** `CREATE_FAMILY_DOCUMENT` from Revit 2024's `English\Electrical-Default_Metric.rte`
to `%TEMP%\heron-work\electrical-mi\electrical-mi.rvt`; `CREATE_WALL` x2 on Level 1 (a 10 x 5 m box of
`Generic - 200mm` and a wall across it at x = 5000); `PLACE_ROOMS placeKind=spaces` at 2500,2500 and 7500,2500 -
spaces 809148 and 809149, bounded, 248 sq ft each. `REPORT_ELECTRICAL_SETTINGS`: wire types *"THWN" Copper, 60,
THWN* and *"XHHW" Copper, 60, XHHW* (not the *"90 C"* the 2026-11-02 job file guessed); area-based load types
*General Lighting* 10 W/m2 and *General Power* 50 W/m2; no node. Plan of Level 1: *1 - Power*. The job file with
these names is `tools/jobs/electrical-mi-revit2024-2026-11-14.yaml` - `2 job(s): 1 PASS, 1 POSITIVE EMPTY`.

| # | Result | What was seen |
|---|---|---|
| MI2 | **NOT RUN - already PROVEN** | `add-wire-type` was signed 2026-11-13 |
| MI3 | **POSITIVE EMPTY - the arrangement cannot work** | Positive, the two spaces: `typesAdded 1` (*"Added "Office lighting" ... 25 W/m2, 25 VA/m2, power factor 1, load classification "Lighting""* - 25, not 2.3 or 269), but *"Revit made 0 there, the whole level at once"* and each space *"has no electrical load area inside it"* - `areasAssigned 0`. Negative, the five walls: each *"is not a space or an electrical load area - left out"*. Three rolled-back probes found why: on Revit 2024 load areas are made only in regions closed by **Area Based Load Boundary** lines - [row 5b-1659](../fragment-issues/row-5b-1659.md). For the owner's hands: draw those lines round each room, then run MI3 again |
| MI4 | **PASS** | Positive: *"Added "TX-1" (transformer, id 809154), fed from nothing, feeds 0, total load 0 VA"*, `added 1`. Negative `switchboard`: *""switchboard" is not a kind of node - powerSource, bus, transformer, transferSwitch or equipmentLoad. Never guessed."*, `added 0`. Draft written, gap *no second route* |
| MI5 | **NEEDS THE OWNER** | The connections need nodes KEPT first, and a DRAFT card's change is kept only through `try-once`, whose Keep is his |
| MI6 | **NEEDS THE OWNER** | Revit's own dialogs, by hand |

NX4's Revit 2024 half ran on this model too - see [Group NX](group-nx.md). *electrical-mi* holds, kept: the
five walls and two spaces; nothing else.

**Signed 2026-11-15, as Ajmal PS, on the owner's word** (*"Yes, sign all ten"*), commit 6c3c49d3 - `add-electrical-analytical-node` PROVEN (MI4).

### Ready to run (2026-12-09)

Written by J14 in a cloud session with no Revit - nothing below has run. Model: `electrical-mi` (`%TEMP%\heron-work\electrical-mi`), Revit 2024. Every command with `HERON_CLIENT_ID=heron-pc` set; each `--write` without `--apply` is ROLLED BACK. Work on a saved copy where a step says **Keep**.

| # | Do | Pass | Fail |
|---|---|---|---|
| MI2 | `python tools/batch-prove.py tools/jobs/j14-mi-electrical-mi-release2024-2026-12-09.yaml --release 2024 --session <pid>` (dry-run first - `add-wire-type` is PROVEN on 2020 only). Then three commands: `python mcp/client/heron_bridge_client.py fragment add-wire-type --write --set "name=XLPE 4C" --set material=copper --set temperatureRating=60 --set insulation=THWN`; the same with `--set material=Copper --set temperatureRating=90`; the same with `temperatureRating=60` and no `insulation` | Job PASS. Lower-case copper: named *differs only in capitals*, `added` 0. Rating 90: refused, the ratings listed. No insulation: added with the rating's only insulation, or refused with the list. Write down the template's names | Any by-hand case adds a wire type it should not, or a name is guessed |
| MI3 | By hand first: Analyze > Area Based Load Boundary - a closed loop round each room on Level 1; save. Then `python tools/batch-prove.py tools/jobs/j14-mi-electrical-mi-revit2024-2026-12-09.yaml --session <pid>` (dry-run first). Then, nothing selected, in the chat: *"add an area-based load type Office lighting at 25 W/m2, load classification Lighting"* - **Keep** (a DRAFT card's one run is always asked); then *"add an area-based load type Office lighting at 40 W/m2"* | Job PASS: `areasAssigned` 2, 25 W/m2 in the type's properties - not 2.3, not 269. Chat 40: skipped "already here at 25 W/m2 - left as it is". Look whether each load area sits inside its space - write it down | `areasAssigned` 0 with the lines drawn; 2.3 or 269 W/m2; the 40 changes the type |
| MI5 | In the chat, on a saved copy, each **Keep** if Revit asks: *"add a power source node called Utility"*; *"add a transformer node TX-1 fed from Utility"*; *"add a bus node MDB fed from TX-1"*. Then rolled back: `python mcp/client/heron_bridge_client.py fragment add-electrical-analytical-node --write --set name=TX-1 --set upstream=MDB`; `python mcp/client/heron_bridge_client.py fragment add-electrical-analytical-node --write --set name=MDB --set "upstream=the transformer node"`; with MI3's load kept, `python mcp/client/heron_bridge_client.py fragment add-electrical-analytical-node --write --set "name=Office lighting" --set upstream=MDB`. Open the Power Distribution System view | TX-1 under Utility, MDB under TX-1. TX-1 to MDB: refused "already fed from \"Utility\" - Heron never disconnects". "the transformer node": refused, the nodes listed. The load under MDB. Write down each node's total load | TX-1 moved off Utility; a name guessed |
| MI6 | By hand on a copy of the saved file: Electrical Settings > Wiring Types > Add, Analyze > Area Based Load, Power Distribution System - make the same wire type, load type, load and connections | The same values as the reports gave; Undo takes each back as one entry | A value differs from the report |
