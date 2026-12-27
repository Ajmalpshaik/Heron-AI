# Needs checking — Group PR

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone. **The
> register's rules, and every group's place in it, are on that page.** A new row for this group goes in
> this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads it back
> into the register for every tool that reads it, so a row here is seen exactly as it was seen there.

## Group PR - Ask to Delete: the switch off stops Revit's Delete box and a DRAFT's Keep or Discard - BUILT, NOT RUN IN REVIT (2026-11-23)

**Tracked as GitHub issue [#898](https://github.com/Ajmalpshaik/Heron-AI/issues/898) since 2026-11-23** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** [D-197](../decisions/D-197.md), asked for and accepted by the owner on 2026-11-23. A sixth switch, *Ask to
Delete*, in Heron's Settings. It is held in Revit's memory and on at every start. Off, Revit shows neither D-142's
Delete box nor D-119's Keep or Discard for a DRAFT's one run. The add-in compiles for Revit 2020 to 2027
(`tools/check-compile.py`), and `tests/test_ask_to_delete.py` holds the wiring as text. **None of it has met a
Revit.** Rebuild the add-in and restart Revit first (`python tools/heron-ready.py`). That needs Revit closed, so it
is the owner's step.

| Change | Files | Checks |
|---|---|---|
| The Ask to Delete row in Settings, its question on the way off, held in memory and on at Revit start | `Commands.cs` (`AskToDeleteToggleCommand`), `HeronPermissions.cs` | PR1, PR2 |
| Off: a kept change that deletes is kept with no Delete box and says so first | `RevitFragmentDelete.cs` (`DeleteGate`, `WithDeleteUnasked`), `RevitFragment.cs` | PR3, PR4 |
| Off: a DRAFT's one run is kept with no box, and its record says nobody was asked | `RevitFragment.cs` (`WithUnasked`), `heron_bridge_client.py` (`try-once`) | PR5 |
| `info` says `askToDelete`; `revit_health` and `heron_diagnose` print a line when it is off | `BridgeServer.cs`, `heron_health.py`, `heron_mcp_server.py`, `heron_diagnose.py` | PR6 |

**The models: scratch copies, never a working model.** A scratch project saved for it in `%TEMP%\heron-work\pr`,
for example a new project from the default template with four walls drawn by hand and saved. The DRAFT for PR5 is
any MODIFY DRAFT whose version has not been kept once.

**Matched to the recorded proofs, 2026-12-03 (session R6, a cloud session with no Revit; issue #898).** All six items are add-in and client changes, not cards, so no card proof can answer them. Nothing is struck. PR2 and PR5 each note what was seen in passing. PR1 to PR6 are still owed.

| ID | Do this | Pass looks like |
|---|---|---|
| **PR1** | *The switch and its start.* Start Revit and open Heron's Settings. | Six rows ([D-254](../decisions/D-254.md); seven for a short time after PR #2245). *Ask to Delete* reads ON with the line *"Revit asks before a delete, and before an unproven tool's first try is kept."* `revit_health` prints no Ask to Delete line. **Proof read 2026-12-03 (R6, a cloud session, no Revit) - STILL OWED.** No run is recorded. D-197 is still *built, not yet run in Revit*, and the code is on main (`askToDelete` in `BridgeServer.cs`, `RevitFragment.cs`). |
| **PR2** | *Off asks once; on asks nothing; a restart turns it on.* Press Ask to Delete and choose *Keep asking*, then press it again and choose *Stop asking*, then press it once more. Close Revit and start it again. | *Keep asking* leaves it ON and the log says `Ask to Delete toggle: offered, declined. Still on.` *Stop asking* sets it off (`Ask to Delete switch set to False`), and `revit_health` prints the OFF line. Pressing it again turns it on with no question. After the restart it is ON. **Proof read 2026-12-03 (R6, a cloud session, no Revit) - STILL OWED.** Not recorded as run. Kept runs on 2026-11-24 to 2026-11-26 note *"Ask to Delete switch was off in Revit"* (the proofs of `extrude-between-planes`, `link-family-parameter`, `set-family-connector-roles` and `set-family-type-values`; [Group RJ](group-rj.md) RJ1), so the switch exists and off was in use - but nobody wrote down the toggle's question, the log lines or the restart. |
| **PR3** | *On: the Delete box as before.* Changes on, Ask to Delete ON, Ask to Keep off. Select one wall and ask the chat to delete it through `revit_change` (`DELETE_ELEMENTS`). Press *Don't delete*. | The *"Delete 1 element?"* box comes up. *Don't delete* deletes nothing (`delete_declined`), as D-142 / Group HL. **Proof read 2026-12-03 (R6, a cloud session, no Revit) - STILL OWED.** No run of a delete with the switch on is recorded (the Delete box answered *Don't delete*). |
| **PR4** | *Off: no Delete box.* The same, with Ask to Delete OFF. | No box. The wall is gone and Ctrl+Z brings it back as one step. The reply prints *"Revit did not ask before deleting: Ask to Delete is off ..."* first, with `deleteAsked false`, `deletedUnasked 1`. The log says `Delete box: off (Ask to Delete) - 'delete-elements' deletes 1 element(s)`. **Negative:** with Ask to Keep ON as well, the Keep or Discard box still comes up. **Proof read 2026-12-03 (R6, a cloud session, no Revit) - STILL OWED.** No run is recorded of a kept delete with the switch off - the reply's *"Revit did not ask before deleting"* line, `deleteAsked false`, `deletedUnasked 1`, the log line and Ctrl+Z. |
| **PR5** | *Off: a DRAFT's one run with no box.* Ask to Delete OFF. `python mcp/client/heron_bridge_client.py try-once <draft>` on the saved scratch project in front. | No box. The client prints *"NOBODY WAS ASKED"*. The reply has `asked false`, `askSkipped askToDeleteOff`, `kept true`. The banner reads *"Not asked in Revit - Ask to Delete off"*. The once record has `"asked": false`, and its positive phase says nobody looked. Ctrl+Z takes it back. **Negative:** Ask to Delete ON, a second DRAFT: the Keep or Discard box comes up as before. **Proof read 2026-12-03 (R6, a cloud session, no Revit) - STILL OWED.** Seen in passing, not recorded as this check: the kept runs named in PR2 had no Keep or Discard box with the switch off. Not recorded: the client's *"NOBODY WAS ASKED"*, `askSkipped askToDeleteOff`, the banner, the once record's `"asked": false`, Ctrl+Z, and the switch-on negative. |
| **PR6** | *The OFF line, and only then.* With Ask to Delete OFF, run `revit_health`, then `heron_diagnose`. Turn it ON and run both again. | Off: both print *"Ask to Delete is OFF in this Revit right now ..."* under that Revit. On: neither prints an Ask to Delete line. **Proof read 2026-12-03 (R6, a cloud session, no Revit) - STILL OWED.** No run is recorded of the OFF line in `revit_health` or `heron_diagnose`. |

## Ready to run (2026-12-09)

*Written 2026-12-09 in a cloud session with no Revit (session J25, issue #898). Nothing here has run.* All six
are add-in and client checks - no card, so no job file. Before them: Revit closed, `python tools/heron-ready.py`,
Revit started. A scratch project in `%TEMP%\heron-work\pr`: new from the default template, four walls drawn by
hand, saved. Changes ON, Ask to Keep OFF unless a step says otherwise.

### PR1 - the switch and its start
Open Heron's Settings. **Pass:** six rows ([D-254](../decisions/D-254.md)); *Ask to Delete* reads ON with *"Revit asks before a delete, and before an unproven tool's first try is kept."* In the chat type *"Run revit_health."* - no Ask to Delete line. **Fail:** five rows, or it reads OFF.

### PR2 - off asks once; on asks nothing; a restart turns it on
1. Press Ask to Delete - choose **Keep asking**. 2. Press it again - choose **Stop asking**; chat: *"Run revit_health."* 3. Press it once more. 4. Close Revit, start it, open Settings.
**Look at:** Heron's log after each press. **Pass:** step 1 still ON, log `Ask to Delete toggle: offered, declined. Still on.`; step 2 OFF, log `Ask to Delete switch set to False`, `revit_health` prints the OFF line; step 3 ON with no question; step 4 ON. **Fail:** any of those not so.

### PR3 - on: the Delete box as before
Ask to Delete ON. Select one wall. Chat: *"Delete the selected wall."* Press **Don't delete**. **Pass:** the *"Delete 1 element?"* box; nothing deleted, reply `delete_declined`. **Fail:** no box.

### PR4 - off: no Delete box
Ask to Delete OFF (Stop asking). Select one wall. Chat: *"Delete the selected wall."* **Pass:** no box; the wall gone; the reply starts *"Revit did not ask before deleting: Ask to Delete is off ..."* with `deleteAsked false`, `deletedUnasked 1`; log `Delete box: off (Ask to Delete) - 'delete-elements' deletes 1 element(s)`; **Ctrl+Z** brings it back in one step. **Negative:** Ask to Keep ON as well, delete another wall - the Keep or Discard box still comes up (press Discard).

### PR5 - off: a DRAFT's one run with no box
Ask to Delete OFF, the saved scratch project in front. `python mcp/client/heron_bridge_client.py try-once refresh-view` (DRAFT, version 1 on main 2026-12-09; if the client says that version was already kept, use any DRAFT at MODIFY it accepts). **Pass:** no box; the client prints *"NOBODY WAS ASKED"*; reply `asked false`, `askSkipped askToDeleteOff`, `kept true`; the banner *"Not asked in Revit - Ask to Delete off"*; the once record `"asked": false`; Ctrl+Z takes it back. **Negative:** Ask to Delete ON, `try-once <a second DRAFT at MODIFY, never kept>` - the Keep or Discard box comes up (press Discard).

### PR6 - the OFF line, and only then
Ask to Delete OFF. Chat: *"Run revit_health, then heron_diagnose."* Turn it ON, ask the same. **Pass:** off - both print *"Ask to Delete is OFF in this Revit right now ..."*; on - neither prints an Ask to Delete line.

**What `refresh-view` shows, noted 2026-12-26** (moved here from a work note retired that day; nothing was run): its
effect exists only on screen - a tag showing the new value - so PR5 above proves the switch and never the card. The
card's own cases are in
[`brain/fragments/refresh-view/tests/cases.yaml`](../../brain/fragments/refresh-view/tests/cases.yaml), read by hand.
