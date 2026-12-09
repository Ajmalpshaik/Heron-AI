# Needs checking — Group JV

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone. **The
> register's rules, and every group's place in it, are on that page.** A new row for this group goes in
> this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads it back
> into the register for every tool that reads it, so a row here is seen exactly as it was seen there.

## Group JV - a circuit that already exists, edited: `EDIT_ELECTRICAL_CIRCUIT` (2026-11-01)

**Tracked as GitHub issue [#1001](https://github.com/Ajmalpshaik/Heron-AI/issues/1001) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Matched to the recorded proofs, 2026-12-03 (session R4, a cloud session with no Revit; issue #1001).** All twelve items are still owed. `EDIT_ELECTRICAL_CIRCUIT` is DEPRECATED (merged into `edit-mep-system` version 2, row 5b-1382), so these rows prove `edit-mep-system`'s circuit half. That card is PROVEN at version 2 (signed 2026-11-14, P1102 MEP, **Revit 2020**), but its proof is the **duct and pipe system half** (`half system`: an air terminal added to *Mechanical Return Air 1*; negative, a return-air terminal refused on a supply system) - Group JW's case, not a circuit. No circuit edit has a recorded run. Each item below was read against the proof block on its card as `main` holds it; nothing was run again and nothing was signed. An item is struck only where a recorded run on a named model ran its own case, positive and negative, on the release it asks.

Asked for in the modeller's words: *"add these lights to circuit 3"*, *"take this socket off its
circuit"*, *"move these circuits to panel DB-2"*, *"disconnect this circuit from its panel"*. Nothing in
Heron edited a circuit that exists - `CREATE_ELECTRICAL_CIRCUIT` makes a new one and can pick a panel
only for the circuit it has just made, and `brain/heron_retrieve.py` on each sentence offered only
readers, the create, `CREATE_WIRES` and `DISCONNECT_CONNECTORS`.

**MOVED 2026-11-04 - THESE ROWS NOW PROVE `EDIT_MEP_SYSTEM` VERSION 2.** On the owner's yes to
[FRAGMENT-ISSUES row 5b-1382](../fragment-issues/section-5b-rows-1376-1400.md), `EDIT_ELECTRICAL_CIRCUIT`
was merged into [`EDIT_MEP_SYSTEM`](../../brain/fragments/edit-mep-system/fragment.yaml) and is
DEPRECATED; its circuit half is that card's version 2, with the same inputs (`edit`, `circuitNumber`,
`circuitPanel`, `panel`) and the same answers, `circuitIds` now `systemIds`. Every command below names
`edit-mep-system`, and the job file's two jobs do too. One rule changed with the merge, the safer kept:
**an add never moves a device** - one already on a circuit of the same kind is skipped and that circuit
named (JV8). Proving the card needs this group's rows AND [Group JW](group-jw.md)'s; sign once both pass.
The table below is the record of the card as it was written.

| What | Where | What it does |
|---|---|---|
| `EDIT_ELECTRICAL_CIRCUIT` (MODIFY) | [`brain/fragments/edit-electrical-circuit`](../../brain/fragments/edit-electrical-circuit/fragment.yaml) | the four buttons of the Electrical Circuits tab on one existing circuit - Add to Circuit, Remove from Circuit, Select Panel, Disconnect Panel - the circuit named by number (and panel), or selected, or the one a selected device is on; every change read back |

**What is done and what is not.** It compiles for all eight releases, 2020 to 2027
(`tools/check-fragments-compile.py`, 2026-11-01, a Linux container). `AddToCircuit`,
`RemoveFromCircuit`, `SelectPanel` and `DisconnectPanel` were read off the shipped assemblies of all
eight with `tools/api-surface --members`. **Nothing here has run in Revit.** The card is DRAFT.

**Not known from the assemblies, and recorded here rather than guessed** (JV6 to JV10 measure them):
what Revit does to a circuit whose last device is taken off - the fragment refuses that whatever the
answer (JV9); whether `AddToCircuit` takes a device already on another circuit of the same kind, and
whether it then leaves the first (JV8); what circuit number `SelectPanel` gives on the new panel (JV4).

**The model - MEP Night Test in Revit 2020**, the model `REPORT_PANEL_CIRCUITS` was proved on
(2026-10-21: 19 panels, 155 circuits). Every run rolled back. The job file is
[`tools/jobs/edit-electrical-circuit-jv-2026-11-01.yaml`](../../tools/jobs/edit-electrical-circuit-jv-2026-11-01.yaml)
(`--dry-run` reads it back and sends nothing; both of its jobs write
`brain/proof-drafts/runs/edit-mep-system.json` since 2026-11-04 - as Group JW's job does - so read each
before running the next).
Every line below with `HERON_CLIENT_ID=heron-pc`, `--session <process id>` when two Revits are
connected, and `< /dev/null`.

| # | Run | Look for |
|---|---|---|
| **JV0** | *Open.* MEP Night Test open and in front in Revit 2020, **nothing selected**, Changes on at the ribbon | The title bar reads *MEP Night Test* **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #1001) - still owed.** No recorded run on a circuit; `edit-mep-system`'s proof is the system half. |
| **JV1** | *Read the arrangement.* `report-panel-circuits` with `panelName=PP-1B`, then with nothing | Circuit 1 on PP-1B and its device count, and which other panels have a circuit 1. **If they differ from the job file's values, change the job file** - never the card **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #1001) - still owed.** No recorded run on a circuit; `edit-mep-system`'s proof is the system half. |
| **JV2** | *Disconnect, the D-30 positive.* The job file's first job | `changed` 1; `report` *taken off PP-1B. IT IS ON NO PANEL NOW* **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #1001) - still owed.** No recorded run on a circuit; `edit-mep-system`'s proof is the system half. |
| **JV3** | *Its negative - THE FIRST CASE TO RUN.* `circuitNumber=1`, no panel | `changed` 0, *NOTHING WAS CHANGED*, every panel with a circuit 1 named; none disconnected **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #1001) - still owed.** No recorded run on a circuit; `edit-mep-system`'s proof is the system half. |
| **JV4** | *Select Panel, the positive.* The job file's second job, PP-1B to PP-1A | `changed` 1; `report` *moved from PP-1B to PP-1A, where it is circuit N* - **record N** **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #1001) - still owed.** No recorded run on a circuit; `edit-mep-system`'s proof is the system half. |
| **JV5** | *Its negative.* `panel=PP-1B`, the panel it is on | `changed` 0, *already on PP-1B*; its circuit number unchanged **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #1001) - still owed.** No recorded run on a circuit; `edit-mep-system`'s proof is the system half. |
| **JV6** | *Remove from Circuit.* By hand: select two of circuit 1's devices on PP-1B in a plan, `validate edit-mep-system --write --set edit=remove` with no circuit named | `changed` 2; `report` *9 device(s) before, 7 after* (or the counts JV1 read) **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #1001) - still owed.** No recorded run on a circuit; `edit-mep-system`'s proof is the system half. |
| **JV7** | *Add to Circuit.* Each run rolls back, so JV6's two devices are back on the circuit; select instead two devices of the same system type that are on **no** circuit, `--set edit=add --set circuitNumber=1 --set circuitPanel=PP-1B` | `changed` 2, the counts before and after **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #1001) - still owed.** No recorded run on a circuit; `edit-mep-system`'s proof is the system half. |
| **JV8** | *A device already on another circuit.* One device of a PP-2B circuit selected, `edit=add`, circuit 1 on PP-1B | Since 2026-11-04 (`EDIT_MEP_SYSTEM` version 2): both circuits Power, so `changed` 0, *NOTHING WAS CHANGED*, the device named as on the PP-2B circuit already, to be taken off it first - and still on it. **Record** the two circuits' kinds as Revit reads them; a finding *IS NO LONGER ON* would mean Revit moved one, which the rule forbids **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #1001) - still owed.** No recorded run on a circuit; `edit-mep-system`'s proof is the system half. |
| **JV9** | *Every device off - the Article 7 case.* All of circuit 1's devices on PP-1B selected, `edit=remove` | `changed` 0, *NOTHING WAS CHANGED*, the finding saying it would leave the circuit empty; the circuit still there **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #1001) - still owed.** No recorded run on a circuit; `edit-mep-system`'s proof is the system half. |
| **JV10** | *A selection left over.* One device of a PP-2B circuit selected, `edit=disconnect`, circuit 1 on PP-1B named | `changed` 1, circuit 1 on PP-1B **alone**; the finding saying the selection was not used **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #1001) - still owed.** No recorded run on a circuit; `edit-mep-system`'s proof is the system half. |
| **JV11** | *Kept, through `try-once`, on the modeller's yes.* Disconnect, as JV2, on a saved copy | Keep: PP-1B's panel schedule without the circuit; then `REPORT_PANEL_CIRCUITS` lists it on no panel - the second route **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #1001) - still owed.** No recorded run on a circuit; `edit-mep-system`'s proof is the system half. |

**Then sign**, on the owner's word only: `python brain/heron_validate.py accept edit-mep-system
--by "Ajmal PS"` (`edit-electrical-circuit` until 2026-11-04) once its positive and negative pass here
and in Group JW, and `heron-status` set to PROVEN in the same
change. A row that fails is recorded here and the card corrected; nothing in a row changes to make it
pass.

**Routing, measured 2026-11-01 in a cloud container on its `model` backend, re-ranker absent** - the
owner's PC ranks with `model+rerank`, which is **NOT RUN** here and, since [D-201](../decisions/D-201.md) (2026-11-26), cannot be run anywhere: the re-ranker is removed and the PC ranks on `model`, the backend this was measured on; and since [D-203](../decisions/D-203.md) the same day it ranks on `lexical`, which this was not measured on. The four sentences above reach this card
by identity. *"remove this light from the circuit"*, *"change the panel of circuit 5 to LP-2"* and *"add
this receptacle to the existing circuit"* reach it ranked; on the same tree without it they reached
`SELECT_BY_ELECTRICAL_CIRCUIT` or `REPORT_PANEL_CIRCUITS`. **Two sentences it took when it was written**, each
measured against the same tree without this card: *"circuit these sockets"*, which
`CREATE_ELECTRICAL_CIRCUIT`'s routing table claims - a coin toss on fusion, pulled by *"take this socket
off its circuit"* - and *"what is on circuit 3"*, a question `SELECT_BY_ELECTRICAL_CIRCUIT`'s table
claims, which reached this write whenever the host did not mark it a question (D-128) - pulled by *"add
these lights to circuit 3"*. The modeller's own sentences on this card were not weakened to buy them
back. ~~**JV12** - declare each on the card that answers it.~~ **DONE 2026-11-01**, [row
5b-1356](../fragment-issues/section-5b-rows-1351-1375.md): *"circuit these sockets"* declared on
`CREATE_ELECTRICAL_CIRCUIT`, *"what is on circuit 3"* on `SELECT_BY_ELECTRICAL_CIRCUIT`, and this card
named in the routing tables of both and of `REPORT_PANEL_CIRCUITS`. Each sentence now reaches its card
by identity (scratch store, `model` backend). All three cards are PROVEN; the edit is outside `impl/`, so
no fingerprint moved. **On merging main the same day** `CREATE_ELECTRICAL_CIRCUIT` had been merged into `CREATE_MEP_SYSTEM` and retired, so *"circuit these sockets"* and this card's routing row moved to `CREATE_MEP_SYSTEM` (DRAFT); a retired card claims nothing.

### Ready to run (2026-12-09)

Written by J14 in a cloud session with no Revit - nothing below has run. `edit-mep-system` is PROVEN on Revit 2020 (its duct and pipe half), so `edit-electrical-circuit-jv-2026-11-01.yaml` says ALREADY for both jobs; the circuit half is run as single commands. Model: **MEP Night Test**, Revit 2020. Every command with `HERON_CLIENT_ID=heron-pc` set; each `--write` without `--apply` is ROLLED BACK. Read the binding note on every answer: its count must be the selection you made. JV12 is already struck above (DONE 2026-11-01) - nothing to run.

| # | Do | Pass | Fail |
|---|---|---|---|
| JV0 | Open MEP Night Test in Revit 2020, in front, nothing selected | Title bar *MEP Night Test* | - |
| JV1 | `python mcp/client/heron_bridge_client.py fragment report-panel-circuits --set panelName=PP-1B`, then `python mcp/client/heron_bridge_client.py fragment report-panel-circuits` | Circuit 1 on PP-1B with its device count (9 on 2026-10-21), and which other panels have a circuit 1. Use these numbers below | - |
| JV3 | Negative FIRST: `python mcp/client/heron_bridge_client.py fragment edit-mep-system --write --set edit=disconnect --set circuitNumber=1` | `changed` 0, NOTHING WAS CHANGED, every panel with a circuit 1 named | Any circuit disconnected |
| JV2 | `python mcp/client/heron_bridge_client.py fragment edit-mep-system --write --set edit=disconnect --set circuitNumber=1 --set circuitPanel=PP-1B` | `changed` 1, "taken off PP-1B. IT IS ON NO PANEL NOW" | `changed` 0 |
| JV4 | `python mcp/client/heron_bridge_client.py fragment edit-mep-system --write --set "edit=select panel" --set circuitNumber=1 --set circuitPanel=PP-1B --set panel=PP-1A` | `changed` 1, "moved from PP-1B to PP-1A, where it is circuit N" - write N down | `changed` 0 |
| JV5 | `python mcp/client/heron_bridge_client.py fragment edit-mep-system --write --set "edit=select panel" --set circuitNumber=1 --set circuitPanel=PP-1B --set panel=PP-1B` | `changed` 0, "already on PP-1B", number unchanged | Renumbered |
| JV6 | In a plan, select two of circuit 1's devices on PP-1B by hand. `python mcp/client/heron_bridge_client.py fragment edit-mep-system --write --set edit=remove` | `changed` 2, devices 9 before, 7 after (or JV1's counts) | Other counts, or the binding note not (2) |
| JV7 | Select two devices of the same system type on **no** circuit. `python mcp/client/heron_bridge_client.py fragment edit-mep-system --write --set edit=add --set circuitNumber=1 --set circuitPanel=PP-1B` | `changed` 2, counts before and after | `changed` 0 |
| JV8 | Select one device on a PP-2B circuit. `python mcp/client/heron_bridge_client.py fragment edit-mep-system --write --set edit=add --set circuitNumber=1 --set circuitPanel=PP-1B` | `changed` 0, NOTHING WAS CHANGED, the device named as already on the PP-2B circuit, still on it. Write down both circuits' kinds | "IS NO LONGER ON" - Revit moved it |
| JV9 | Select ALL of circuit 1's devices on PP-1B. `python mcp/client/heron_bridge_client.py fragment edit-mep-system --write --set edit=remove` | `changed` 0, NOTHING WAS CHANGED, "would leave the circuit empty"; circuit still there | Circuit emptied or deleted |
| JV10 | Select one device on a PP-2B circuit. `python mcp/client/heron_bridge_client.py fragment edit-mep-system --write --set edit=disconnect --set circuitNumber=1 --set circuitPanel=PP-1B` | `changed` 1, circuit 1 on PP-1B alone; finding says the selection was not used | The PP-2B circuit touched |
| JV11 | On a saved copy, in the chat: *"disconnect circuit 1 on PP-1B from its panel"* - **Keep** if Revit asks. Open PP-1B's panel schedule; then ask *"what circuits are on PP-1B"* | Schedule without the circuit; the report lists it on no panel | Circuit still on PP-1B |
