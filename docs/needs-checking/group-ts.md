# Needs checking — Group TS

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group TS - "Save before unproven tools" is taken out: no Settings row, and no run of any tool waits for a saved model (D-250) - BUILT, NOT RUN IN REVIT (2026-12-21)

**Tracked as GitHub issue [#2113](https://github.com/Ajmalpshaik/Heron-AI/issues/2113) since 2026-12-21** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** [D-250](../decisions/D-250.md), on Ajmal PS's word of 2026-12-21, after his answer to
[Group TQ](group-tq.md) check TQ5: the switch had come to matter only to a `try-once` run, and he asked for it
gone. The Settings row, its toggle command, the switch in `HeronPermissions`, the saved-model refusal in
`AskRefusal` and its words are removed; an unsaved model is now only written in Heron's log.

**What has been checked, and where:** without Revit only - `tests/test_save_before_unproven.py` (rewritten: the
switch, row, toggle and refusal are gone), `tests/test_try_once.py`, the keep-question test host, and the add-in
built for Revit 2020 to 2027. **Never run in a Revit.**

**Where:** Ajmal PS's PC, Revit 2024, once this change has merged and the add-in is reinstalled. A NEW project or
a scratch copy - never a working model.

| ID | Do this | Pass looks like |
|---|---|---|
| **TS1** | **The row is gone.** Open Heron > AI Bridge > Settings | Six rows: Changes, Admin, Publish, Ask to Keep, Ask to Delete, Companion - no *Save before unproven tools*, and no *Remember my switches* ([D-254](../decisions/D-254.md); it was the seventh for a short time). The Settings button's tooltip says *Choose what Heron may do, and when it asks you first.* |
| **TS2** | **No save asked, by `try-once`.** On a scratch copy with unsaved changes, `try-once` an unproven MODIFY tool | It runs behind its own Keep or Discard box - no `ask_needs_saved_model` refusal; Heron's log has *"Running an unproven tool on '...' with unsaved changes."*. Discard leaves the copy as it was |
| **TS3** | **Negative: the other refusals stand.** The same `try-once` with that copy NOT the model in front | Refused `ask_needs_model_in_front`, nothing run |

Nothing here signs or promotes anything.
