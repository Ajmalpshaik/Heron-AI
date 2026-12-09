# Needs checking — Group C

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-09-23 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group C — the gate, before anything can move

**Tracked as GitHub issue [#898](https://github.com/Ajmalpshaik/Heron-AI/issues/898) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Reconciled 2026-12-03 (session R1, R1, a cloud session, no Revit; issue [#898](https://github.com/Ajmalpshaik/Heron-AI/issues/898)).** Closed as obsolete: C7 ([D-166](../decisions/D-166.md): the file no longer switches Changes on). C3 and C8 stay owed on the new way of turning the switch on. C5, C9 and C10: nothing recorded since the group was written.

**Do not skip to D.** C3 is what proves the write path cannot fire by accident; testing the move before
it is pointless, because a passing move tells you nothing about whether the gate works.

The gate now sits at **one** place — every operation passes through it before routing, and its risk
comes from `HeronOperationRegistry` rather than from a literal inside the write path. C5 and C6 are what
prove it blocks the right level rather than simply blocking everything, which would pass C3 while being
useless.

| ID | Do this | Pass looks like |
|---|---|---|
| ~~**C1**~~ | Press Emergency Stop — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | **CANNOT BE RUN from 2026-09-06.** |
| ~~**C2**~~ | Press it again — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | **CANNOT BE RUN.** |
| **C3** | With `write.enabled` still **false** (the default — do not change it yet), ask to move ducts | **Refuses**, and names `write.enabled` and the config file path. Nothing goes to Revit **Reconciled 2026-12-03 (R1, a cloud session, no Revit; issue [#898](https://github.com/Ajmalpshaik/Heron-AI/issues/898)) - RE-RUN ON THE NEW WORDING, not struck:** #898 listed it settled, but this file holds no result for it, and since D-166 the refusal names the **Settings** window (`HeronPermissions.cs`), not the switch's file key and the config file path this row expects. |
| ~~**C4**~~ | ~~Press Emergency Stop on, then ask to move ducts~~ | **CANNOT BE RUN.** The two refusals are still written and still distinct in the code ([RevitOperations.cs](../../revit/Heron.Revit.Addin/RevitOperations.cs)), but with no way to set the stop, only the permission refusal can be reached. **Untested from here on** |
| **C5** | With `write.enabled` still false, ask to **select** ducts | **Works.** The gate blocks MODIFY, not READ or EXECUTE — if selecting is refused, the levels are wrong |
| ~~**C6**~~ | Press Emergency Stop on, then ask to count elements — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | **CANNOT BE RUN.** |
| ~~**C7**~~ | Now set `write.enabled = true` in `%APPDATA%\Heron\config\heron.config`. **No restart** — `HeronPermissions.Allows` reads that file fresh on every check, so the change lands on the next request. The instruction to restart was here, and in the refusal message, until 2026-09-06; both said it, neither needed it | — **CLOSED 2026-12-03, not passed - obsolete (R1, a cloud session, no Revit; issue [#898](https://github.com/Ajmalpshaik/Heron-AI/issues/898)):** the row switches Changes on by editing the settings file and expects the next request to be permitted. [D-166](../decisions/D-166.md) (Accepted 2026-11-16, built, not yet run in Revit) holds Changes, Admin and Publish in Revit's memory, off at every start; a line in that file is ignored, and Settings is the only way to turn one on. The opposite case - the file must NOT switch Changes on - is [Group OB](group-ob.md)'s OB3, still owed. |
| **C8** | Ask to move ducts again | **It is now permitted** (a preview appears). If it still refuses, `write.enabled` is not being read — that exact bug existed until 2026-08-28: the key was read but never *declared*, so `Load()` dropped it silently and the refusal told you to set the thing you had just set **Reconciled 2026-12-03 (R1, a cloud session, no Revit; issue [#898](https://github.com/Ajmalpshaik/Heron-AI/issues/898)) - RE-RUN, not struck:** #898 listed it settled, but this file holds no result for it. C7 is closed; the owner presses Changes ON in Settings (D-166) instead, then the request is asked - *"now permitted"* is still the pass. |
| **C9** | `revit_health` | First line is a four-state rollup — `Heron: HEALTHY / WARNING / DEGRADED / FAILED`. With writing on it must show **WARNING** on the write gate and say the path is unproven |
| **C10** | Set `revit.operationTimeoutSeconds = 120`, restart Revit, then make Revit busy long enough to time out | The message is *"Revit started the request but has not finished"* — **not** *"no answer"*. Proves the client's deadline follows the add-in's setting instead of the old hardcoded 90 s |

### Ready to run (2026-12-09)

*Written by session J4 for issue [#898](https://github.com/Ajmalpshaik/Heron-AI/issues/898) - a cloud session, no Revit, nothing run, nothing struck. Every step is taken from the row above it; where a value needs the model it reads `OWNER:`. The switches are turned on and off only in Heron's Settings window (Heron > AI Bridge > Settings, [D-150](../decisions/D-150.md)); they are off at every Revit start and a line in Heron's settings file never turns one on ([D-166](../decisions/D-166.md)).*

Any scratch model with ducts. The switch is the **Changes** row in Settings (D-150, D-166) - not a key in the settings file.

- **C3** - Changes OFF. Type: *"move the selected ducts up 200 mm"*. PASS: refused, the refusal names the **Settings** window (D-166's wording), nothing reaches Revit (no audit line, no Undo entry). FAIL: a preview or a move.
- **C5** - Changes OFF. Type: *"select all ducts"*. PASS: the ducts are selected. FAIL: refused - the gate is blocking reads.
- **C8** - Turn Changes ON in Settings; ask the move again. PASS: now permitted - the change runs (Keep or Discard box if Ask to Keep is on). FAIL: still refused.
- **C9** - Changes ON. Type: *"check Heron's health"*. PASS: first line `Heron: HEALTHY / WARNING / DEGRADED / FAILED`, showing WARNING on the write gate. Write down the exact first line.
- **C10** - Set `revit.operationTimeoutSeconds` to 120 in the settings file (a timeout, not a switch), restart Revit, then OWNER: <a request that keeps Revit busy longer than 120 s on this model>. PASS: *"Revit started the request but has not finished"*. FAIL: *"no answer"*. Put the setting back afterwards.
