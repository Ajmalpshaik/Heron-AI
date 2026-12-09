# Needs checking — Group LP

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone. **The
> register's rules, and every group's place in it, are on that page.** A new row for this group goes in
> this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads it back
> into the register for every tool that reads it, so a row here is seen exactly as it was seen there.

## Group LP - a rigid duct turned into flex between the same two fittings, and Connect Into with a fixture's right connector: `CONVERT_TO_FLEX_DUCT`, `CONNECT_INTO_MAIN` (2026-11-02)

**Tracked as GitHub issue [#1001](https://github.com/Ajmalpshaik/Heron-AI/issues/1001) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**2026-12-03 (session B9, issue [#922](https://github.com/Ajmalpshaik/Heron-AI/issues/922), [D-231](../decisions/D-231.md)): `CONNECT_INTO_MAIN` is merged back into `CONNECT_AIR_TERMINALS` (version 4) and DEPRECATED.** The job file's two Connect Into jobs run `connect-air-terminals` now, with `filter-elements-by-category` as their setup step; LP3 to LP5 are the same runs as [Group PZ](group-pz.md)'s PZ8 to PZ10, and one run answers both.

**Reconciled against main 2026-12-03 (R3, a cloud session, no Revit; nothing was run).** `convert-to-flex-duct` went from version 1 to 2 and is PROVEN there (2026-11-21); `connect-into-main` is DRAFT at version 1 with no proof; `create-flex-duct` and `create-flex-pipe` were retired on 2026-11-01.

Asked for in the modeller's words: *"convert this last duct run to the diffuser into flex duct"*, *"change these
short ducts to flex"*, *"connect this diffuser into the main duct"*, *"connect this sink into the waste pipe"* and
*"tap this equipment into the main"* - Revit's Systems > Convert to Flex Duct and Connect Into. Revit has no API
call for either. heron-duplicate-checker's method: Convert to Flex Duct is a **look-alike** of `CREATE_DUCT_RUNS`
(which draws new flex along points and joins nothing; its predecessors `CREATE_FLEX_DUCT` and `CREATE_FLEX_PIPE` are
retired into it), so a new card; Connect Into **overlaps** `CONNECT_AIR_TERMINALS`, which already taps
terminals into the duct handed in and branches sprinklers and fixtures to the pipe handed in, so that card was
widened to version 3 rather than a second written - while it was DRAFT. **The same day main's #795 proved
`CONNECT_AIR_TERMINALS` version 2 on Revit 2024**, against code without version 3, so version 3 moved line for
line to a card of its own, `CONNECT_INTO_MAIN` (FRG-MEP-089, MODIFY, DRAFT), with its two sentences and its cases;
`CONNECT_AIR_TERMINALS` keeps main's proved code byte for byte. Folding it back once proved is the owner's call. `FIT_MEP_JOINTS` and `CONNECT_OPEN_ENDS` (PROVEN) join pieces
already drawn and were not touched.

| What | Where | What it does |
|---|---|---|
| `CONVERT_TO_FLEX_DUCT` (MODIFY) | [`brain/fragments/convert-to-flex-duct`](../../brain/fragments/convert-to-flex-duct/fragment.yaml) | Each **straight duct with exactly two joined ends** and nothing tapped into its side is **removed** and a flex duct of the type **named - never guessed** (not named or not found lists the loaded flex duct types with their shapes) is drawn between the same two fittings or terminals, joined at both ends, at the rigid duct's size, system and level. A flex type of another shape, a duct over `maxLengthMm`, a placeholder, flex, pipe or a borrowed element is named and left. Each duct is its own sub-transaction: Revit deleting more than what hangs on the duct, either fitting gone, a size or system Revit changes, or an open end **puts that duct back**. Every rigid duct removed by id (`flexDucts`, `removed`, `notConverted`) |
| `CONNECT_INTO_MAIN` (MODIFY) - `CONNECT_AIR_TERMINALS` version 3, moved | [`brain/fragments/connect-into-main`](../../brain/fragments/connect-into-main/fragment.yaml) | **Connect Into**: the main is only ever one handed in. A fixture with **more than one open pipe connector** - a sink's waste, cold and hot - uses only the connector whose system classification is the main's; none or more than one matching draws nothing and names the connectors. **`created`** holds every element made - the tap fitting Revit cut for a terminal, and each riser and arm of a branch. Otherwise `CONNECT_AIR_TERMINALS` version 2's code, unchanged |

**What is done and what is not.** Both compile for all eight releases, 2020 to 2027
(`tools/check-fragments-compile.py`, 2026-11-02, a Linux container). Read off the shipped assemblies with
`tools/api-surface --members`, the same 2020 to 2027: `Creation.Document.NewFlexDuct(Connector, Connector,
FlexDuctType)`, `Document.Delete(ElementId)`, `Element.GetDependentElements`, `Connector` `ConnectorType`, `AllRefs`,
`Owner`, `Origin`, `Shape`, `IsConnected` and `PipeSystemType`, `MEPCurve` `ConnectorManager`, `ReferenceLevel`,
`Diameter`, `Width`, `Height`, `MEPCurveType.Shape`, `MEPSystemType.SystemClassification`, `FamilyInstance.MEPModel`,
`WorksharingUtils.GetCheckoutStatus`. **Nothing here has run in Revit.** Both cards are DRAFT. **Only Revit can
settle** whether deleting a branch duct leaves its takeoff in place (if Revit deletes the takeoff with it, the card
puts the duct back and says so - LP2 records which); whether `NewFlexDuct` takes the rigid duct's size from the
fittings or needs it set; and whether a connector's `PipeSystemType` name matches its system type's classification
name on a real sink family. **Not done:** Connect Into from **equipment** - *"tap this equipment into the main"* is
not declared on any card; a duct connector on mechanical equipment still goes to the air-terminal tap call, and a
sideways pipe connector is still refused.

**Routing.** `tools/check-routing.py` on its own scratch store, on a copy of the tree at `d73d605` and on this
change (`model` backend): no question answered by a write; claimed and not reached 67 before and 67 after. Adding
`CONVERT_TO_FLEX_DUCT` pulled *"run flex to that diffuser"* - `CREATE_DUCT_RUNS`' own routing row - onto the new
card; it is declared on `CREATE_DUCT_RUNS` (DRAFT, card only) and reaches it again by identity -
[row 5b-1396](../fragment-issues/section-5b-rows-1376-1400.md), FIXED. On the keyword route alone one line was added,
*"what level is this equipment on"* (`READ_ELEMENT_LEVEL` second there, neither card of this change first); the
host's lookup still answers it with `READ_ELEMENT_LEVEL` by identity. The four declared sentences reach their cards
by identity; *"tap this equipment into the main"* reaches `CONNECT_AIR_TERMINALS` on the hybrid route, as before.
Since version 3 moved to `CONNECT_INTO_MAIN`, its two sentences reach that card by identity (`heron_retrieve.find`
on a scratch store, 2026-11-02, Revit 2024, 2027 and none named).

**The models** - scratch projects from Revit's metric Mechanical and Plumbing templates, saved under
`%TEMP%\heron-work`, never a working model. Every write here is ROLLED BACK unless the modeller keeps it. The job
file is
[`tools/jobs/flex-and-connect-into-lp-2026-11-02.yaml`](../../tools/jobs/flex-and-connect-into-lp-2026-11-02.yaml)
(`--dry-run` reads it back and sends nothing). Every line below with `HERON_CLIENT_ID=heron-pc`,
`--session <process id>` when two Revits are connected, and `< /dev/null`.

| # | Run | Look for |
|---|---|---|
| **LP1** | *Arrange.* `flex-lp`: in "Level 1" on Supply Air, a round 300 mm main with a takeoff to a round 200 mm straight D1 (about 1200 mm) ending in a round-neck diffuser; a round 200 mm straight D2 (about 800 mm) between two elbows; a rectangular 300x200 straight D3 between two elbows; a round 200 mm straight D4 joined at one end only - write down every id and the round flex duct type's exact name. `connect-lp`: one diffuser, open, under one straight supply duct. `sink-lp`: one sink (sanitary facing down, cold, hot) above one straight Sanitary pipe; `sink-lp-two`, the same plus a straight Domestic Cold Water pipe. Save each | The ids, and the flex type's name in the type selector |
| **LP2** | *Convert to flex - D-30 positive and negative, THE NEGATIVE FIRST.* The job file's first job, `--write`, rolled back | Negative, `flexDuctType` "Flex": nothing changed, the loaded flex duct types listed with their shapes. Positive: D1 and D2 removed and replaced by flex joined at both ends, d200 on Supply Air; the main (*something is tapped into its side*), D3 (*rectangular ... round*) and D4 (*an end is not joined*) named and still rigid. **RECORD whether the takeoff and the diffuser are still there after D1 went** |
| **LP3** | *Connect Into, a diffuser - D-30 positive and negative, THE NEGATIVE FIRST.* The job file's second job (`connect-into-main`), `--write`, rolled back | Negative, `maxDistanceMm` 10: the diffuser in `noDuctNear`, `created` empty. Positive: `connected` 1, `created` the takeoff's id, the finding naming it; read `moved` (row 5b-187) |
| **LP4** | *Connect Into, a sink - D-30 positive and negative, THE NEGATIVE FIRST.* The job file's third job (`connect-into-main`), `--write`, rolled back | Negative, `ducts` "Ducts": nothing drawn, *no straight pipe was handed in as a main*. Positive: riser and arm from the **sanitary** connector on the Sanitary pipe's type and system, their ids in `created`; cold and hot still open |
| **LP5** | *Never guessed - the version 3 rule, `CONNECT_INTO_MAIN`.* `sink-lp-two`, the sink selected, `ducts` "Pipes", `maxDistanceMm` 1500, `--write`, rolled back | Nothing drawn; `refused` names the sink's three connectors and both systems - *hand in the one main its connector belongs on* |
| **LP6** | *The second route.* Revit's own Convert to Flex Duct on D1 and Connect Into on the diffuser and the sink, by hand on copies of the same saved files | The same fittings joined, the same takeoff kept or gone, the same sizes and systems as the reports gave; Undo takes each run back as one entry |

### Ready to run (2026-12-09)

Written by J14 in a cloud session with no Revit - nothing below has run. Every line with
`HERON_CLIENT_ID=heron-pc` and `--session <pid>`; Ask to Keep OFF; Revit 2024. `convert-to-flex-duct` is PROVEN v2 on
Revit 2024 (Ducts OI31), so LP2 is a one-off command, not a batch job. LP3 and LP4 are one card
(`connect-air-terminals` v4, DRAFT) in two files, so one run record never replaces the other unread.

- **LP1 - by hand.** Make `flex-lp`, `connect-lp`, `sink-lp`, `sink-lp-two` as LP1 says and save. Write down D1-D4's ids
  and the round flex type's exact name.
- **LP2 - command, `flex-lp`.** First the negative, then the positive:
  `python mcp/client/heron_bridge_client.py fragment convert-to-flex-duct --in flex-lp --write --setup filter-elements-by-category --setup set-selection --set categories=Ducts --set "inViewOnly=FloorPlan: Level 1" --set flexDuctType=Flex < /dev/null`,
  then `flexDuctType=<the round flex type's name from LP1>`. PASS: negative changes nothing and lists the flex types;
  positive replaces D1 and D2, names the main, D3 and D4 as left. RECORD whether the takeoff and diffuser survive D1.
  FAIL: the main, D3 or D4 converted, or anything changed by the negative.
- **LP3 - job file.** `python tools/batch-prove.py tools/jobs/j14-lp-connect-lp-revit2024-2026-12-09.yaml --dry-run`, then
  without. PASS: negative `created` empty; positive `connected 1`, `created` the takeoff's id. Read and review the draft.
- **LP4 - job file, after LP3's draft is read.** `python tools/batch-prove.py tools/jobs/j14-lp-sink-lp-revit2024-2026-12-09.yaml --dry-run`,
  then without and with `--replace`. PASS: negative nothing drawn; positive riser and arm from the sanitary connector,
  cold and hot still open. FAIL: a branch from the cold or hot connector.
- **LP5 - command, `sink-lp-two`.**
  `python mcp/client/heron_bridge_client.py fragment connect-air-terminals --in sink-lp-two --write --setup filter-elements-by-category --setup set-selection --set "categories=Plumbing Fixtures" --set "inViewOnly=FloorPlan: Level 1" --set ducts=Pipes --set maxDistanceMm=1500 < /dev/null`.
  PASS: nothing drawn; `refused` names the three connectors and both systems. FAIL: any pipe drawn.
- **LP6 - by hand.** Revit's Convert to Flex Duct on D1 and Connect Into on the diffuser and the sink, on copies of the
  saved files. PASS: the same fittings joined, the same takeoff kept or gone, the same sizes and systems as LP2-LP4's
  transcripts; Undo takes each back as one entry.
