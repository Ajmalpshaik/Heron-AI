# Needs checking — Group DH

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-10-12 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group DH - element ids typed back into Heron, through a read that names each one (2026-10-12)

**Tracked as GitHub issue [#992](https://github.com/Ajmalpshaik/Heron-AI/issues/992) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Reconciled against main 2026-12-03 (R3, a cloud session, no Revit; nothing was run).** `filter-elements-by-id` is PROVEN at version 2 and has not moved since this group was written (proof 2026-10-18, Project2, Revit 2020: five walls named, negative empty ids; signed 2026-10-19). DH10 is struck. DH3 is already struck; DH2 and DH4 stay owed because the proof ran walls and an empty list, not this group's three equipment units and the id that names nothing.

On Revit 2020, `PLACE_FAMILY_INSTANCES` answered with the ids of three new units - 8453537, 8453556,
8453557 - and no capability would take them back. To turn and mirror each one, the chat selected it
with `SELECT_IN_REGION` drawn round a spot only that unit stood in
([row 5b-441](../fragment-issues/section-5b-rows-426-450.md)).

**What was built, by widening - no new capability.** The add-in's binder takes ids typed as digits for
the need named `elementIds`, **on a read only**, matched as TEXT against `ElementId.ToString()` in the
document being read; `FILTER_ELEMENTS_BY_ID` version 2 (FRG-ELE-003) adds `named`, each element's id,
category and "Family: Type". A change then takes exactly those elements:

    revit_read   FILTER_ELEMENTS_BY_ID   elementIds=8453537
    revit_change ROTATE_ELEMENTS         angleRadians=1.5708, pivot=<the unit's point in mm>
                 expect_from="filter-elements-by-id where elementIds=8453537"

**Refused by name before anything binds:** an id naming nothing in the model being read (every one
named, nothing bound), an id beside a name, an id typed twice, and typed ids on a write. Version 1's
proof is kept as a record and the card reads STALE until it is proved again.

**Measured without Revit, 2026-10-12.** The text rules (`HeronBindingNote.TypedIds`,
`TypedIdsNotFound`, `TypedIdsOnAWrite`) pass `tests/test_binding_note.py` on this PC, which also
reads `RevitFragment.cs` for the read-only guard and for no `new ElementId(` in code;
`tests/test_how_to_type.py` holds the hint to the same C#. The fragment compiles on all eight
releases (`tools/check-fragments-compile.py`). **Nothing below has run in Revit** - in particular,
that `ElementId.ToString()` prints exactly the digits Revit shows in Manage > IDs of Selection is
read from the add-in's own use of it (`Describe`, `HeronLiveState`), not measured here.

Never on a model the owner works in: a scratch copy, named in each answer. With
`HERON_CLIENT_ID=heron-pc`, `--session <process id>` when two Revits are connected, and
`< /dev/null` on every line.

| # | Run | Look for |
|---|---|---|
| **DH1** | Arrange on **Revit 2020**, a scratch copy of a project: `PLACE_FAMILY_INSTANCES` three units of one mechanical equipment type at three points, kept. Write down `placed` | three ids, and the three units visible where asked |
| **DH2** | Positive: `revit_read FILTER_ELEMENTS_BY_ID elementIds=<the three ids, as printed>` | `elements` 3, `missing` 0, and `named` "3 element(s): <id> Mechanical Equipment - "<Family>: <Type>"; ..." in the order typed - each matching the Properties palette with that unit selected (the second route: Manage > Select by ID, the same three) **Proof read 2026-12-03 (R3, a cloud session, no Revit) - STILL OWED.** The version 2 proof read five walls by id (positive) and an empty list (negative); this item's three equipment units and its second route were not run. |
| ~~**DH3**~~ | The chain: `revit_change ROTATE_ELEMENTS` on ONE of them - DH2 again with only its id, then… — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | only that unit turns, and only the second mirrors; the third does not move. |
| **DH4** | **Negative - an id naming nothing:** `elementIds=<one real id>, 99999999` | **refused**, naming 99999999, "1 of the 2" and the model; NOTHING WAS BOUND - the real id is not bound alone, and no fragment ran **Proof read 2026-12-03 (R3, a cloud session, no Revit) - STILL OWED.** The version 2 proof's negative was an empty id list, not a real id plus one that names nothing; the 99999999 case was not run. |
| **DH5** | The other refusals, each its own call: `<id>, Level 1`; `<id>, <the same id>`; an id read in DH1, after Ctrl+Z has removed that unit | each refused with its reason, nothing bound. The undone one is named as naming nothing |
| **DH6** | `expect_from` that disagrees: DH2 with id A, then ROTATE with `where elementIds=<id B>` | **refused** `chain_inputs_differ`; nothing turned - the carry check, not this row's, but the half that makes the read-then-write safe |
| **DH7** | The write guard: a scratch card under a MODIFY contract declaring `elementIds` (request), typed ids | **refused**, naming FILTER_ELEMENTS_BY_ID and expect_from. No production card declares it today, so this is a scratch run only |
| **DH8** | An element TYPE's id (from a type list) and a view's id | found, and `named` names the type, and the view by its name with its category |
| **DH9** | DH2 and DH4 on **Revit 2024** and **2027** - 64-bit ids, the release where the constructor changed | the same answers. Compiled on all eight releases; what Revit DOES was measured on none **Revit 2024 half held 2026-11-20 on Revit 2024 (build 24.3.60.12, add-in 0.2.0.0), *Rig 1040* - a file copy of `night-1116\rig.rvt` (Heron's DefaultMetric scratch with kept walls, floors, beams) in `%TEMP%\heron-work\issues-1120`, for issue [#899](https://github.com/Ajmalpshaik/Heron-AI/issues/899):** DH2 - `FILTER_ELEMENTS_BY_ID elementIds=352528, 352589, 352591`: `elements` 3, `missing` 0, *"3 element(s): 352528 Floors - \"Floor: Generic 150mm\"; 352589 Structural Framing - \"UB-Universal Beams: UB305x165x40\"; 352591 Structural Framing - ..."*, in the order typed; DH4 - `elementIds=352528, 99999999`: `bad_request_value`, *"1 of the 2 element id(s) typed name no element in 'Rig 1040': 99999999 ... NOTHING WAS BOUND."* Not struck: the 2027 half is owed. |
| ~~**DH10**~~ | The signature, on the owner's word only, after DH2, DH3 and DH4 | `python brain/heron_validate.py accept filter-elements-by-id --by "Ajmal PS"` **PASSED - matched 2026-12-03 (R3, a cloud session, no Revit) to the result already recorded; nothing was run again.** `filter-elements-by-id` was signed PROVEN at version 2 (proof 2026-10-18, Project2, Revit 2020) and DH3 is struck as passed; the card has not moved since. |

### Ready to run (2026-12-09)

**Written 2026-12-09 in a cloud session with no Revit - nothing below has been run, and no result is claimed.**
`filter-elements-by-id` (version 2), `place-family-instances` and `rotate-elements` are PROVEN, so no batch job
applies; every row is by hand or from the chat. `C` is `python mcp/client/heron_bridge_client.py`, from the Heron
folder, `HERON_CLIENT_ID=heron-pc`, `--session <pid>` when two Revits are connected. For DH6 set one
`HERON_CONVERSATION_ID` of your own for both commands, and free the model after with `C release` run with it.
Revit 2020 for DH1-DH8, a scratch copy of a project; Ask to Keep off.

| # | Do | Look at | PASS | FAIL |
|---|---|---|---|---|
| DH1 | Chat: *"place three `<type>` units on Level 1 at 0,0, 3000,0 and 6000,0"* - OWNER: name one mechanical equipment type the scratch copy has loaded. Write down the three ids the answer gives (`placed`) | the answer; the plan | three ids, three units where asked | fewer than three ids |
| DH2 | `C fragment --in "<scratch>" filter-elements-by-id --set "elementIds=<id1>, <id2>, <id3>"`. Then Manage > Select by ID with the same three | `elements`, `missing`, `named` | `elements` 3, `missing` 0, `named` *3 element(s): <id> Mechanical Equipment - "<Family>: <Type>"; ...* in the order typed, matching Properties; Select by ID picks the same three | a missing id; another order |
| DH4 | `C fragment --in "<scratch>" filter-elements-by-id --set "elementIds=<id1>, 99999999"` | the refusal | refused naming 99999999, "1 of the 2" and the model; NOTHING WAS BOUND | `<id1>` bound alone |
| DH5 | The same command, each its own call: `elementIds=<id1>, Level 1`; `elementIds=<id1>, <id1>`; then Ctrl+Z the placement of one unit (or delete it in the scratch copy) and ask for its id | each refusal | each refused with its reason, nothing bound; the removed one named as naming nothing | anything bound |
| DH6 | `C fragment --in "<scratch>" filter-elements-by-id --set "elementIds=<id1>"`; then `C fragment --in "<scratch>" rotate-elements --set angleRadians=1.5708 --write --expect-from "filter-elements-by-id where elementIds=<id2>"` | the second answer; the plan | refused `chain_inputs_differ`; nothing turned | a unit turned |
| DH7 | Skip unless the owner asks: it needs a throwaway card under a MODIFY contract declaring `elementIds`, made for the session and deleted by name after; nothing production declares it | the refusal | refused naming FILTER_ELEMENTS_BY_ID and expect_from | the write bound typed ids |
| DH8 | Read a type id (*"list the mechanical equipment types with their ids"*) and a view id (Manage > IDs of Selection on a view in the Project Browser); `C fragment --in "<scratch>" filter-elements-by-id --set "elementIds=<type id>, <view id>"` | `named` | both found; the type named as its family and type; the view by its name and category | either missing |
| DH9 | Revit 2027 only (the 2024 half is held, above): DH2 and DH4 on a scratch copy | the same fields | the same answers as on 2024 | any difference - the 64-bit id is the point |

**Not built here, and recorded:** `PLACE_FAMILY_INSTANCES` leaves `placed` and `made`, not the
`created` every other creator leaves, so `expect_from="place-family-instances"` cannot hand its
units to `ROTATE_ELEMENTS` directly - row 5b-441 says why that was not the fix for this job.

## Ready to run (2026-12-09)

*Written by session J1, a cloud session with no Revit, from this file's rows and the cards - **nothing here was run**. Scratch copies only, never a live project. Record each result in this file's own row, as the row says; tick nothing here.*

**DH9 - the Revit 2027 half** (issue #899, row 5b-221).
- **DH2 on 2027 is a job file:** [`tools/jobs/j1-ids-and-detail-item-revit2027-2026-12-09.yaml`](../../tools/jobs/j1-ids-and-detail-item-revit2027-2026-12-09.yaml), job 1 - its header has the commands (`--release 2027`).
- **DH4 on 2027 is a refusal, so it is a chat check.** In the 2027 copy of *Rig 1040*, type in the chat: *"select elements by id: 352528, 99999999"* (`FILTER_ELEMENTS_BY_ID`).
- **Pass:** `bad_request_value`, naming 99999999, *"1 of the 2"* and the model, and *NOTHING WAS BOUND*. **Fail:** 352528 bound alone, or any fragment ran.
