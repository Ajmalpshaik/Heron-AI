# Needs checking — Group UK

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-12-27 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group UK - what a run on Revit 2024 found on 2026-12-27, repaired - NOT RUN SINCE

**Tracked as GitHub issue [#2367](https://github.com/Ajmalpshaik/Heron-AI/issues/2367) since 2026-12-27** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** each of these was seen in a real Revit 2024 and repaired the same day with no Revit. The code compiles and the
tests hold, and nothing else is known of the repairs. **Not tested in Revit, and nothing here is a proof.**

**Where:** **a new scratch model only, never a real job model.** Revit 2024 first. UK1 and UK2 once more on a release before
2023, where Revit has no call that unlocks a slot.

**How the calls are written:** each line of `values` is one `name=value`. `[ ]` is what to fill in from the scratch model.

| ID | Do this | Pass looks like |
|---|---|---|
| | *EDIT_PANEL_SCHEDULE version 2* ([row 5b-2424](../fragment-issues/row-5b-2424.md), [row 5b-2425](../fragment-issues/row-5b-2425.md)) | |
| **UK1** | **A spare put in and taken out.** `revit_change` `EDIT_PANEL_SCHEDULE`, `panelName=[LP-1]`, `edit=add spare`, `slots=[9]`; the same with `edit=remove spare`. Then `edit=add space` and `edit=remove space` on that slot. Then one Undo | Removed: *slot 9: was spare, locked, so it was unlocked first, now empty*, and the schedule shows the slot empty. The space the same. One Undo brings the last one back, **locked as it was**: look at the lock in the schedule. |
| **UK2** | **A spare and a space moved.** Put a spare in slot 9, then `edit=move`, `slots=slot [9]`, `toSlot=[11]`. The same with a space | *The spare in slot 9: was in slot 9, now in slot 11*, unlocked for the move and locked again. Slot 9 is empty, slot 11 is a spare **and shows locked**, every other circuit is where it was. **Write down** whether Revit kept the lock on the empty slot, and what Revit says if it will not move a spare at all. |
| **UK3** | **A circuit somebody locked.** Lock a circuit by hand in the schedule, then `edit=move`, `slots=[5]`, `toSlot=[11]`; then `edit=unlock`, `slots=[5]`; the move again; then `edit=lock`, `slots=[11]`; then the lock again. Once with a three-pole circuit, one of its slots named | **Must refuse** the first: it names slot 5 and says to unlock it first, and the circuit is still there and still locked. The unlock, the move and the lock each count 1. The second lock counts 0 and says it was locked already, and the outcome reads NOTHING CHANGED. Three poles: any other slot that locked with it is named. |
| **UK4** | **A panel with no name.** Blank the *Panel Name* of a panel that has a schedule, then `edit=add spare`, `slots=first free` with `panelName=[a name no panel has]` | **Must refuse:** the names there are, then *1 panel(s) with a schedule carry no Panel Name (ids ...)* with that panel's id. Never *none* alone. |
| | *TAG_ELEMENTS_IN_VIEW version 8* ([row 5b-2426](../fragment-issues/row-5b-2426.md)) | |
| **UK5** | **The leader word.** Three untagged ducts selected: `revit_change` `TAG_ELEMENTS_IN_VIEW`, `view=[the plan]`, `leader=always`. Then `leader=yes`; Undo; `leader=straight`; Undo; `leader=no`; Undo; no `leader` line at all | **Must refuse** the first: the outcome reads REFUSED, *'always' is not a leader this knows*, and no tag is placed. *yes* and *straight*: a leader on all three. *no* and left out: tagged with none. |
| | *SET_ENERGY_SETTINGS and SET_MECHANICAL_SETTINGS* ([row 5b-2427](../fragment-issues/row-5b-2427.md)), Admin on | |
| **UK6** | **A setting that is already so.** `revit_change` `SET_ENERGY_SETTINGS`, `settings=building type=[the one it has]`; then another type; then `SET_MECHANICAL_SETTINGS`, `settings=duct connector separator=[the one it has]`; then another. Put both back | Already so: the outcome reads NOTHING CHANGED, not KEPT. Changed: KEPT. Before and after are still printed. |
| | *revit_view_image* ([row 5b-2428](../fragment-issues/row-5b-2428.md)), nothing repaired: a look for the cause | |
| **UK7** | **A picture round a tag.** Tag a duct in a plan. `revit_view_image`, `view=[the plan]`, `around=[the tag's id]`: with that plan open in front, then closed, then with a tag that prints no text | Write down which of the three says *has no extent in the plan*. |

Nothing here signs or promotes anything.
