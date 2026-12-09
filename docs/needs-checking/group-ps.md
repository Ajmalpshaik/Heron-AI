# Needs checking — Group PS

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone. **The
> register's rules, and every group's place in it, are on that page.** A new row for this group goes in
> this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads it back
> into the register for every tool that reads it, so a row here is seen exactly as it was seen there.

## Group PS - a kept delete names what went: every deleted id's category and name, read before it went, and a form's own sketches counted together: `DELETE_ELEMENTS` version 3 - BUILT, NOT RUN IN REVIT (2026-11-23)

**Tracked as GitHub issue [#1283](https://github.com/Ajmalpshaik/Heron-AI/issues/1283) since 2026-11-23** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** [row 5b-1996](../fragment-issues/row-5b-1996.md). On 2026-11-23 (Revit 2020, add-in 0.3.0.0, family documents)
the owner pressed Delete in Revit's box several times while the reply could not say what the extra elements were:
`alsoWent 1`, `alsoWent 220`, and a run record holding only `{"change": "deleted", "id": "9021"}`.
[`DELETE_ELEMENTS`](../../brain/fragments/delete-elements/fragment.yaml) version 3 tries each delete first in a
`SubTransaction` it rolls back, reads every id the trial returns while it still exists, then deletes for real.
`deletedWhat` names every deleted id (`category | name | why it went`); `deletedByCategory` counts it. It compiles for
Revit 2020 to 2027 (`tools/check-fragments-compile.py`) and every member it calls exists on every release
(`tools/check-api-surface.py`). **None of it has met a Revit.** This is LOCAL work: a cloud session cannot do it.
Rebuild and restart Revit first (`python tools/heron-ready.py`) - that needs Revit closed, so it is the owner's step.

| Change | Files | Checks |
|---|---|---|
| The trial delete, rolled back, and every id it returns read before the real delete | `brain/fragments/delete-elements/impl/any/fragment.cs` | PS1, PS3, PS4 |
| `deletedWhat` and `deletedByCategory`, a form's own sketch counted as "their sketches" | the same | PS1, PS2, PS3 |

**The models: scratch copies, never a working model.** Saved for it in `%TEMP%\heron-work\ps`: a family (a new
Generic Model family with 3 extrusions drawn by hand, and one nested family loaded with two types, one unused), and a
scratch project with 4 ducts drawn on their own and one floor. Ask to Delete ON, so Revit's Delete box comes up -
its own count and category list is the second source every check compares against.

**Matched to the recorded proofs, 2026-12-03 (session R6, a cloud session with no Revit; issue #1283).** The card has moved on from version 3 to version 5 and is PROVEN there, but that proof deleted rooms, not the forms, type, ducts or floor these checks use. Every item is marked to re-run on version 5; none is struck. Nothing was run again.

**Audited 2026-12-09 (session A21, a cloud session with no Revit; issue #1283).** The card is now version 6, PROVEN 2026-12-05 on Revit 2024 (`brain/fragments/delete-elements/fragment.yaml`, `version: 6` and its `proof:` block). That proof deleted 10 Air Terminals - no form, family type, duct or floor - so it answers none of PS1 to PS4. Read *version 5* in the items below as the card's current version; every item is still owed, none is struck.

| ID | Do this | Pass looks like |
|---|---|---|
| **PS1** | *Forms and their sketches.* In the scratch family select the 3 extrusions and ask the chat to delete them through `revit_change` (`DELETE_ELEMENTS`). Press Delete in Revit's box. Then read the run record with `heron_run_record`. | The box's count equals `deleted`. `deletedByCategory` begins *"N deleted = 3 form(s) + their sketches"*, and its sketch(es), sketch plane(s) and sketch line(s) add up to `alsoWent`. `deletedWhat` has one entry per deleted id, every extra one ending *"of form <id>"* with one of the three form ids. The run record holds every `deletedWhat` entry. **Proof read 2026-12-03 (R6, a cloud session, no Revit) - RE-RUN ON VERSION 5.** `delete-elements` moved on to version 5 (version 4 checks the count the yes named; version 5 returns that stop as a refusal) and is PROVEN there (signed 2026-11-26), Revit 2020, on-mep, rolled back. That proof deleted 78 Rooms and Revit's delete took 81: `deletedWhat` held 81 entries and `deletedByCategory` read *"81 deleted. Asked for 78: Rooms 78. Also went 3: (no category) Element 3"*, each read before the delete; its negative was `expectedCount=80`, stopped before anything went. No family, form or sketch was deleted, and Revit's own Delete box was not compared. **RUN 2026-12-03 - the wording held; the box count and the run record are owed (not struck).** Owner's laptop, Revit 2020 (Heron session 17256, add-in 0.4.0.0, main 0e055742), CLI `fragment ... --write`, rolled back; output `%TEMP%\heron-work\session-1203\out\`. Scratch family *qs-free* (a copy of qs-scratch from before its forms were grouped), the 2 free extrusions 2684 and 2691 (`filter-elements-by-id`, then `delete-elements --expect-from filter-elements-by-id`): `deleted` 14, `deletedByCategory` *"14 deleted = 2 form(s) + their sketches. Asked for 2: (no category) Extrusion 2. Also went 12: the 2 form(s)' own sketches 12 (2 sketch(es), 2 sketch plane(s), 8 sketch line(s))"* - 2 + 2 + 8 = `alsoWent` 12; `deletedWhat` 14 entries (the command line does not print them - row 5b-2153). Owed: Revit's Delete box count against `deleted` and `heron_run_record` through a chat, the owner pressing Delete (`ps1.txt`). |
| **PS2** | *A type and what Revit took with it.* In the scratch family select the unused nested type and delete it. | `deletedWhat` names the type *"asked for"* with its category and name, and any extra id *"went with <the type's id>"* with a category that matches what Revit's own box listed for it. `deletedByCategory` says *"Asked for 1: ..."* and, when something else went, *"Also went N: <category> N"* - never *"form(s)"*. **Proof read 2026-12-03 (R6, a cloud session, no Revit) - RE-RUN ON VERSION 5.** `delete-elements` moved on to version 5 (version 4 checks the count the yes named; version 5 returns that stop as a refusal) and is PROVEN there (signed 2026-11-26), Revit 2020, on-mep, rolled back. That proof deleted 78 Rooms and Revit's delete took 81: `deletedWhat` held 81 entries and `deletedByCategory` read *"81 deleted. Asked for 78: Rooms 78. Also went 3: (no category) Element 3"*, each read before the delete; its negative was `expectedCount=80`, stopped before anything went. No nested family type was deleted. |
| **PS3** | *THE NEGATIVE CASE, by tracking (D-53) - a different delete, a different answer.* In the scratch project select the 4 ducts and delete them; then undo, select the floor and delete it. | Ducts: *"4 deleted. Asked for 4: Ducts 4. Nothing else went."*, 4 entries each *"Ducts \| <type name> \| asked for"*. Floor: the floor *"asked for"* and its own sketch's parts by category under *"Also went"* - **not** counted as *"their sketches"*, which is for a form only. Nothing in either says NOT READ. **Proof read 2026-12-03 (R6, a cloud session, no Revit) - RE-RUN ON VERSION 5.** `delete-elements` moved on to version 5 (version 4 checks the count the yes named; version 5 returns that stop as a refusal) and is PROVEN there (signed 2026-11-26), Revit 2020, on-mep, rolled back. That proof deleted 78 Rooms and Revit's delete took 81: `deletedWhat` held 81 entries and `deletedByCategory` read *"81 deleted. Asked for 78: Rooms 78. Also went 3: (no category) Element 3"*, each read before the delete; its negative was `expectedCount=80`, stopped before anything went. No ducts or floor were deleted, so the two different answers of this item's tracking negative have not been seen. |
| **PS4** | *The trial leaves nothing behind.* Repeat PS3's duct delete and press Don't delete; then repeat it and press Delete, and Ctrl+Z once. | Don't delete: all 4 ducts are still there and the undo list has no Heron entry. Delete: the box listed exactly the count `deleted` reports - not double - no warning appears that the same delete without Heron does not raise, and one Ctrl+Z brings back exactly what `deleted` listed. **Proof read 2026-12-03 (R6, a cloud session, no Revit) - RE-RUN ON VERSION 5.** `delete-elements` moved on to version 5 (version 4 checks the count the yes named; version 5 returns that stop as a refusal) and is PROVEN there (signed 2026-11-26), Revit 2020, on-mep, rolled back. That proof deleted 78 Rooms and Revit's delete took 81: `deletedWhat` held 81 entries and `deletedByCategory` read *"81 deleted. Asked for 78: Rooms 78. Also went 3: (no category) Element 3"*, each read before the delete; its negative was `expectedCount=80`, stopped before anything went. The runs were all rolled back; Don't delete, Delete and the single Ctrl+Z were not run. |

### Ready to run (2026-12-09)

Written 2026-12-09 in a cloud session with **no Revit** (J26). **NOT RUN.** All four need the chat and the owner's
eyes - Revit's Delete box, Don't delete, Ctrl+Z - so there is no job file: `delete-elements` is PROVEN (version 6),
and a batch never presses a box. Revit 2024 or 2020, whichever the owner opens; **record the release.**

**Before:** `python tools/heron-ready.py` with Revit closed. Ask to Delete **ON**, Ask to Keep as you like.
**OWNER:** check `%TEMP%\heron-work\ps` still holds the scratch family (a Generic Model family, 3 extrusions drawn by
hand, one nested family loaded with two types, one unused) and the scratch project (4 ducts on their own, one floor);
if not, draw them by hand first, as the group's opening paragraph says. Never a job model.

| Check | Type in the chat | Look at | Pass | Fail |
|---|---|---|---|---|
| PS1 | (scratch family in front, the 3 extrusions selected) *"Delete the selected elements."* Press **Delete** in Revit's box. Then *"Show me the run record of that delete."* | Revit's box: its count. The reply: `deleted`, `deletedByCategory`, `deletedWhat`. The run record from `heron_run_record` | Box count = `deleted`. `deletedByCategory` begins *"N deleted = 3 form(s) + their sketches"*, sketches + sketch planes + sketch lines = `alsoWent`. Every extra `deletedWhat` entry ends *"of form <id>"*. The run record holds every `deletedWhat` entry | Box count differs from `deleted`; any entry NOT READ; run record shorter than `deletedWhat` |
| PS2 | (Ctrl+Z first; the unused nested type selected in the Project Browser) *"Delete the selected type."* Press **Delete** | Box's list, and `deletedWhat` / `deletedByCategory` | The type *"asked for"* with category and name; any extra *"went with <type id>"*, category as the box listed it; *"Asked for 1: ..."*; never *"form(s)"* | *"form(s)"* appears, or an extra entry's category differs from the box |
| PS3 | (scratch project) select the 4 ducts: *"Delete the selected ducts."* Press **Delete**, then Ctrl+Z. Select the floor: *"Delete the selected floor."* Press **Delete**, then Ctrl+Z | Both replies | Ducts: *"4 deleted. Asked for 4: Ducts 4. Nothing else went."*, 4 entries *"Ducts \| <type> \| asked for"*. Floor: *"asked for"* plus its sketch parts under *"Also went"*, **not** *"their sketches"*. No NOT READ in either | The two answers read the same, *"their sketches"* on the floor, or NOT READ |
| PS4 | (the 4 ducts again) *"Delete the selected ducts."* Press **Don't delete**. Then the same sentence, press **Delete**, and Ctrl+Z **once** | The ducts, the undo list, any warning | Don't delete: 4 ducts still there, no Heron entry in the undo list. Delete: the box count = `deleted` (not double), no extra warning, one Ctrl+Z brings back exactly the 4 | A Heron undo entry after Don't delete, a doubled count, or a duct missing after one Ctrl+Z |

Write each result here under a dated Results heading - release, session pid, add-in version, model - and strike a
check only when it held.
