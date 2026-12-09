# Needs checking — Group NO

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone. **The
> register's rules, and every group's place in it, are on that page.** A new row for this group goes in
> this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads it back
> into the register for every tool that reads it, so a row here is seen exactly as it was seen there.

## Group NO - a family connector's shape changed, and a connector moved onto a reference plane: `SET_FAMILY_CONNECTOR_ROLES` version 5 (2026-11-11)

**Tracked as GitHub issue [#1015](https://github.com/Ajmalpshaik/Heron-AI/issues/1015) since 2026-11-16** - #871 struck NO1 and NO9, and on 2026-11-19 NO0, NO2 to NO5, NO7 and NO8 were struck on the run record of 2026-11-12 below. ~~**NO6 waits for the owner's word in that issue:** it ran on a connector Heron put on the plane, not one placed by hand with Place on Work Plane as the row asks - *counts*, and it is struck; *run it*, and it moves to a Revit run.~~ **Answered 2026-11-21: *run it*** - the owner asked the session for the best choice, and it is this one: the fault this group exists for was a connector placed **by hand**, and one Heron places may not sit on the plane the same way, so only a hand-placed run answers NO6. It is a Revit 2024 run now, tracked in issue [#901](https://github.com/Ajmalpshaik/Heron-AI/issues/901) beside row 5b-1567's owed Revit 2024 proof entry. Every result stays in this file.

Tracked as GitHub issue [#901](https://github.com/Ajmalpshaik/Heron-AI/issues/901) since 2026-11-21: check NO6 - tick it there.

Found missing on 2026-11-11 while finishing the owner's diffuser plenum families on Revit 2020: a hand-placed
duct connector could not be made round, its whole set-up took three or four calls, and it could not sit on a
reference plane without a solid under it. Both were closed by widening the PROVEN card that edits a connector
already in the family, so it is DRAFT again until this group is run. Why, and what is not known, is
[FRAGMENT-ISSUES rows 5b-1566 and 5b-1567](../fragment-issues/section-5b-rows-401-425.md); the lock that is still
missing is row 5b-1568.

| What | Where | What it does |
|---|---|---|
| `SET_FAMILY_CONNECTOR_ROLES` version 5 (MODIFY) | [`brain/fragments/set-family-connector-roles`](../../brain/fragments/set-family-connector-roles/fragment.yaml) | `settings` takes "shape=Round / Rectangular / Oval" on a duct connector, through its Shape parameter, with `sizeParameters` counted against the new shape; and "host=<reference plane>" on Revit 2023 on, moving the connector onto the plane where it sat. Everything else version 4's |

**What is done and what is not.** The card compiles on all eight releases, 2020 to 2027, with the whole library
(`tools/check-fragments-compile.py`, 2026-11-11, the owner's PC). **Nothing had run in Revit when this group was written** - the Revit 2020 run of 2026-11-12 is under
the table.

**The model - a SAVED scratch family, never the owner's own families** (not the KDF diffusers, not the plenum
boxes). File, New, Family, the metric Mechanical Equipment template, saved as "Heron Connector Shape Test" under
`%TEMP%\heron-work\connector-no`. **NO1-NO3 and NO7-NO9 on Revit 2020** (the owner's release for these families);
**NO4-NO6 on Revit 2024** (`ChangeHostReference` is 2023 on) - the same family saved up to 2024 as a copy. Every
call with `HERON_CLIENT_ID=heron-pc`, `--session <process id>` when two Revits are connected, and `< /dev/null`.

**The arrangement (NO0), made with Heron's own PROVEN tools and KEPT, except one connector placed by hand:**
Length type parameters "Box Width" = 400, "Box Depth" = 300, "Neck Diameter" = 250 and an Air Flow type parameter
"Designed_Air_Flow" = 94.4 L/s (`ADD_FAMILY_PARAMETERS`, `SET_FAMILY_TYPE_VALUES`); a reference plane "Box Top" at
Z 300 and "Box Front" at Y -150 (`CREATE_REFERENCE_PLANES`); a box from Ref. Level to "Box Top"
(`EXTRUDE_BETWEEN_PLANES`); **by hand**, a duct connector on the box's top face (Create, Duct Connector, on the
face) - Revit makes it Rectangular 304.8 x 304.8; a pipe connector on the face lying on "Box Front"
(`ADD_FAMILY_CONNECTOR`, "Domestic Cold Water", sized by Neck Diameter). Record both connectors' ids
(`REPORT_FAMILY_CONNECTORS`). Save.

| # | Run | Look for |
|---|---|---|
| ~~**NO0**~~ | Open and arrange, KEEP it, as above — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | The title bar names the scratch family; the hand-placed connector reads Rectangular 304.8… |
| ~~**NO1**~~ | Shape and its size in one call - connectors "Box Top", settings "shape=Round; sizeParameters=Neck… — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | Positive: changed "shape rectangular -> round", "diameter <- Neck Diameter"; read back… |
| ~~**NO2**~~ | Oval and back - "shape=Oval; sizeParameters=Box Width, Box Depth", then (separately)… — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | Oval 400 x 300, width and height driven; rectangular read back; Triangle refused, nothing… |
| ~~**NO3**~~ | The whole set-up in one call - "shape=Round; sizeParameters=Neck Diameter; system=Supply Air… — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | Positive: all six changed and read back. |
| ~~**NO4**~~ | Revit 2024: onto the plane - the connector made on the box's top face by `ADD_FAMILY_CONNECTOR`… — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | Changed "hosted on the reference plane Box Top" at the point it sat, still pointing up… |
| ~~**NO5**~~ | Revit 2024 negatives - "host=Center (Left/Right)" (a vertical plane, the connector pointing up)… — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | Each refused - not square to the way it points; no such plane - nothing changed Held… |
| **NO6** | *Revit 2024: a hand-placed work-plane connector* - place a duct connector by hand with Place on Work Plane on "Box Top", then settings "shape=Round; sizeParameters=Neck Diameter" naming it by its id; rolled back | It is found by its id (and by "Box Top"); round and sized - the honest way round on 2020 works the same **Reconciled 2026-12-03 (R1, a cloud session, no Revit; issue [#901](https://github.com/Ajmalpshaik/Heron-AI/issues/901)) - unchanged:** `SET_FAMILY_CONNECTOR_ROLES` is PROVEN version 7 now (2026-12-02, *Heron Prove Unit*, Revit 2020) and `ADD_FAMILY_CONNECTOR` version 10 (2026-11-30, Revit 2020); both proofs are Revit 2020, so the Revit 2024 hand-placed work-plane connector, and row 5b-1567's owed Revit 2024 proof entry, are still owed. |
| ~~**NO7**~~ | Revit 2020: the refusal - "host=Box Top" — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | Refused naming Revit 2020, ChangeHostReference arriving in 2023, and both ways round… |
| ~~**NO8**~~ | Version 4's own proven case, re-proved - on "Heron Connector Ticks Test" (or a fresh copy of its… — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | Version 4's answer and its refusal, word for word Held - the run record of 2026-11-12… |
| ~~**NO9**~~ | The proof - `heron validate` on NO1 (positive) and NO1's negative, Revit 2020; then the signing — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | A proof block naming the model, both cases and a fingerprint; the card PROVEN again on… |

**Run 2026-11-12, Revit 2020, session 45552, on "Heron Connector Shape Test" (every run rolled back; records in `%TEMP%\heron-work\connector-no`).** NO0 made with Heron's PROVEN tools - the pipe connector is id 2572 on "Box Front", the hand-placed duct connector id 2583 on "Box Top", Rectangular 304.8 x 304.8 as expected. **NO1's first run refused "has no Shape in this Revit"** - the card read a parameter a family connector has not got; the Shape is `CONNECTOR_PROFILE_TYPE` (row 5b-1577), fixed the same day. With the fix: **NO1, NO2, NO3, NO7 and NO8 held**, both halves each - the answers are on row 5b-1577. NO2's "then shape=Rectangular" was not run on its own: on a rolled-back family the connector is rectangular already, so it would only test "was already". **NO9:** proof from NO1, signed by Ajmal PS on 2026-11-12 - the card is PROVEN on Revit 2020. **NO4 and NO5 run 2026-11-12 on Revit 2024** (session 44572, a fresh copy of the arrangement, "Heron Connector Shape Test 2024", duct connector 2805 made by `ADD_FAMILY_CONNECTOR`): hosted on "Box Top" at the point it sat, and with it hosted the box was deleted and the connector STAYED - without the host it went with the box (row 5b-1578). Both NO5 negatives refused. **NO6 run 2026-11-12, Revit 2024** (session 50264): connector 2805 hosted on "Box Top" and KEPT, the box then deleted - the hosted connector stayed and the pipe connector on the box's face went with it; on that plane-only connector, named by its id, "shape=Round; sizeParameters=Neck Diameter" held and the size alone was refused (row 5b-1581). It was put on the plane by Heron, not placed by hand with Place on Work Plane. **Every row of Group NO has now run.**
**Also on Revit 2024, 2026-11-12:** NO1 run again on that family with the fixed code (connector 2805, rectangular from `ADD_FAMILY_CONNECTOR`) - both halves held, rolled back; the 2024 entry of the proof is signed by Ajmal PS, 2026-11-12. And the lock row 5b-1568 asked about was measured: no reference to align or dimension a connector to - an API limit (row 5b-1580).

## Ready to run (2026-12-09)

*Written by session J1, a cloud session with no Revit, from this file's rows and the cards - **nothing here was run**. Scratch copies only, never a live project. Record each result in this file's own row, as the row says; tick nothing here.*

**NO6 - a hand-placed work-plane connector on Revit 2024** (issue #901, row 5b-1567).
- **By hand,** in the NO scratch family on Revit 2024: Create > Duct Connector, *Place on Work Plane*, pick "Box Top". Read its Element ID (Manage > IDs of Selection).
- **Type in the chat:** *"set the family connector <that id> to shape=Round; sizeParameters=Neck Diameter, rolled back - don't keep it"* (`SET_FAMILY_CONNECTOR_ROLES`).
- **Pass:** found by its id (and by "Box Top"); round and sized; nothing kept. **Fail:** not found, or found but not round/sized. The 2020 honest-way-round works the same - say if it does not.
