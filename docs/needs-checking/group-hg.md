# Needs checking — Group HG

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-10-18 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads it, so a row here is seen
> exactly as it was seen there.

## Group HG - the Ask to Keep switch, and one Keep per job: D-138 (2026-10-18)

**Tracked as GitHub issue [#898](https://github.com/Ajmalpshaik/Heron-AI/issues/898) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Reconciled 2026-12-03 (session R1, R1, a cloud session, no Revit; issue [#898](https://github.com/Ajmalpshaik/Heron-AI/issues/898)) - re-run on the new version.** HG1 to HG3 name the *Ask to Keep* button on the ribbon and its padlock picture; [D-150](../decisions/D-150.md) moved the switch into Heron's Settings window on 2026-11-07, and [D-197](../decisions/D-197.md) (2026-11-23) added an *Ask to Delete* switch that changes when a box is shown. Run the rows from Settings and read the box's new wording. Nothing recorded since the group was written; every item is still owed.

[D-138](../decisions/D-138.md) (accepted by the owner 2026-10-18, by asking for it) supersedes
[D-126](../decisions/D-126.md) item 5 in part, from [row 5b-1101](../fragment-issues/section-5b-rows-1101-1125.md).
**What changed.** An *Ask to Keep* button beside Changes, Admin and Publish turns Revit's Keep or Discard
box on and off - it writes `write.askBeforeKeeping`, asks once on the way off and never on the way on,
and starts ON. While it is on, the box has a third link, *"Keep, and keep the rest of this job without
asking"*: it keeps the change, and the same chat's next changes to the same model are kept without the
box until ten minutes pass with none, another chat or model asks, the switch is turned off, the model
closes or Revit closes. A publish and a DRAFT's one run are always asked. Each change is its own undo
step, `Heron: <name>`. **The switch is OFF by default** - the owner's word the same day, *"make the box
off by default"* - and a value nobody can read is off on both sides.

**What is tested and not run.** It compiles for 2020 to 2027. The grant's rule - who holds it, on which
model, for how long, what ends it - is run without Revit by `tests/Heron.KeepQuestion.TestHost`
sections 7 to 10; the wiring is read as text by `tests/test_keep_question.py` sections 8 to 12. **Nothing
here has run in Revit.** Needs the add-in rebuilt from this change and deployed with Revit closed, Changes
ON, a saved test model, and one chat running a family-sized job of PROVEN `revit_change` calls.

| # | Run | Look for |
|---|---|---|
| **HG1** | *Off by default.* On a `heron.config` that does not name `write.askBeforeKeeping` - a new PC, or the line deleted - start Revit and ask the chat for one change - `CREATE_LEVELS`, say (`CREATE_LEVEL` is DEPRECATED) | The switch reads off in Heron's Settings (the old ribbon button read `Ask to Keep off` on the red open padlock). The change: **no box**, kept, ONE undo entry `Heron: <the capability's name as the Undo list shows it>`. `python tools/heron-ready.py --check` lists Ask to Keep as off |
| **HG2** | *Switch on.* Turn **Ask to Keep** on in Heron's Settings, then ask for one change | No window on the way on. The switch reads on in Settings (the old button read `Ask to Keep ON` on the blue closed padlock); `heron.config` holds `write.askBeforeKeeping = true`; the add-in log says *"Ask to Keep switch set to True from Heron's Settings."* The change puts **the box up**, with three links - Keep it, Discard it, and *Keep, and keep the rest of this job without asking* |
| **HG2a** | *Switch off again.* Press **Ask to Keep** in Settings once more and, in the window, press **Stop asking**; ask for one change | The window says what stops and that Ctrl+Z still takes each change back, with **Keep asking** beside **Stop asking**. Settings reads off; the file says `false`; the log says *"Ask to Keep switch set to False from Heron's Settings."* The change: **no box**, kept, one undo entry. **The D-30 negative:** press **Keep asking** instead the first time - the switch and the file do not change, and the log says *"offered, declined. Still on."* |
| **HG3** | *The third link.* With the box up from HG2, press the third link; then ask the same chat for three more changes to the same model, within a few minutes of each other | The first change is kept and its reply says the modeller pressed KEEP, AND KEEP THE REST OF THIS JOB WITHOUT ASKING. The switch's state reads `Keep: rest of job` (the old button's words; write down what Settings shows). The next three: **no box**, each kept, and each reply's verdict begins *"Kept WITHOUT ASKING the modeller, under the grant they gave in Revit at HH:MM"* with the time of the click; the activity banner ends each with *"Kept without asking - job allowed at HH:MM"*. **The D-30 negative:** a Discard of the HG2 box gives no grant - the next change puts the box up |
| **HG4** | *Ten idle minutes.* After HG3, send nothing for more than ten minutes, then ask the same chat for one more change | Within about 15 seconds of the ten minutes the switch goes back to `Ask to Keep ON`, and the add-in log says the grant *"ended - 10 minutes passed with no change from that chat"*. The change puts **the box up**, and the box says the grant ended because ten minutes passed |
| **HG5** | *Another chat.* Give a grant (HG3) in chat A; close chat A, wait for its lease to lapse, and ask a change from chat B on the same model | Chat B's change puts **the box up** and says the grant ended because the change comes from another chat; the log says so. Chat A, back again, is asked too |
| **HG6** | *A publish.* With a grant held (HG3) and Publish ON, ask the same chat for an export (a schedule to CSV, say) | **The box is up**, with only Keep it and Discard it, and it says the grant still stands but an export, a save or a sync is always asked. The change after it, from the same chat, is kept with no box |
| **HG7** | *A DRAFT's try-once.* With a grant held (HG3), on the saved model in front, run a DRAFT fragment once - `python mcp/client/heron_bridge_client.py try-once <draft-fragment>` (D-119), with `HERON_CLIENT_ID` set to that chat's id so it is the same chat | **The box is up**, headed *"'...' is being tried once. Keep what it did?"*, with no third link *(the words since 2026-12-22, [row 5b-2302](../fragment-issues/row-5b-2302.md); it read "has never been proved")* |
| **HG8** | *Ctrl+Z.* After HG3's four kept changes, press Ctrl+Z four times, looking at the undo list before each | Four separate entries, each `Heron: <name>`; each Ctrl+Z takes back exactly one change, newest first - never two at once, never the whole job |
| **HG9** | *The model closes.* With a grant held, close that model and open it again, then ask one change | The log says the grant ended because its model closed; the switch reads `Ask to Keep ON` (as above); the change puts **the box up** |
| **HG10** | *The window fails to draw.* Not arranged on purpose - noted if it happens on any press | The plain Revit question appears instead, Enter landing on **Keep asking**; the add-in log names why the window did not open |

**Since [D-141](../decisions/D-141.md), 2026-10-18:** the grant is held by the chat's own `conversation`, not
by `HERON_CLIENT_ID`, and a model is held by one chat at a time. HG5 runs as written, but chat B waits up to
three minutes unless chat A frees the model. HG7's `HERON_CLIENT_ID` no longer makes a command line *"the
same chat"* - [Group HK](group-hk.md) says what that leaves.

### Ready to run (2026-12-09)

*Written by session J4 for issue [#898](https://github.com/Ajmalpshaik/Heron-AI/issues/898) - a cloud session, no Revit, nothing run, nothing struck. Every step is taken from the row above it; where a value needs the model it reads `OWNER:`. The switches are turned on and off only in Heron's Settings window (Heron > AI Bridge > Settings, [D-150](../decisions/D-150.md)); they are off at every Revit start and a line in Heron's settings file never turns one on ([D-166](../decisions/D-166.md)).*

These rows were written for the ribbon button; since D-150 Ask to Keep is a row in Heron's Settings window - press it there and read its state there. A scratch model, Changes ON in Settings. A model is held by one chat at a time (the note above), so HG5 frees chat A's model first.

- **HG1** - With no `write.askBeforeKeeping` line in the settings file, start Revit. Type: *"create a level called HG1 at 6000 mm"*. PASS: Settings shows Ask to Keep off; no box; kept; one `Heron:` Undo entry; `python tools/heron-ready.py --check` lists Ask to Keep off.
- **HG2** - Turn Ask to Keep ON in Settings; ask one more level. PASS: the box comes up with three links (Keep it, Discard it, keep the rest of this job without asking); the add-in log records the switch set to True.
- **HG2a** - Press Ask to Keep again: first press **Keep asking** (negative - nothing changes, log says *offered, declined. Still on*), then again and press **Stop asking**; ask one change. PASS: no box, kept, one Undo entry.
- **HG3** - With HG2's box up, press the third link; ask three more small changes in the same chat within a few minutes. PASS: no box for the three; each verdict begins *"Kept WITHOUT ASKING the modeller, under the grant they gave in Revit at HH:MM"*. Negative: Discard instead - the next change brings the box.
- **HG4** - After HG3, send nothing for more than ten minutes; ask one change. PASS: the grant ends (log: *10 minutes passed with no change from that chat*), the box comes up and says why.
- **HG5** - Grant in chat A (HG3); close chat A and free its model (*Free this model*, or wait for its lease); ask a change from chat B. PASS: box up, saying the grant ended because the change comes from another chat.
- **HG6** - Grant held, Publish ON in Settings. Type: *"export the OWNER: <a schedule> schedule to CSV in OWNER: <a scratch folder>"*. PASS: box up with only Keep it / Discard it, saying an export is always asked; the next change from the chat is kept with no box.
- **HG7** - Grant held; `python mcp/client/heron_bridge_client.py try-once OWNER: <a DRAFT fragment that changes the model>` on the saved model in front. PASS: box headed *"'...' is being tried once. Keep what it did?"*, no third link. Read the note above: a command line is not *"the same chat"* any more - write down what the box said.
- **HG8** - After HG3, Ctrl+Z four times, reading the Undo list each time. PASS: four separate `Heron: <name>` entries, one taken back per press, newest first.
- **HG9** - Grant held; close the model, open it again, ask one change. PASS: log says the grant ended because its model closed; the box comes up.
- **HG10** - Watching only. If the Settings window ever fails to draw, write down the plain question that came and the add-in log's reason.
