# Needs checking — Group JB

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-10-24 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads it, so a row here is seen
> exactly as it was seen there.

## Group JB - a nested part that came in upside down flips its work plane: `FLIP_ELEMENTS` version 3 (2026-10-24)

**Tracked as GitHub issue [#976](https://github.com/Ajmalpshaik/Heron-AI/issues/976) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

From [row 5b-1335](../fragment-issues/section-5b-rows-1326-1350.md). On Revit 2020 the work-plane-based nested
family *TRG_Duct Accessory_Damper Quadrant Handle*, placed by `PLACE_NESTED_FAMILY` on a front reference
plane made by `CREATE_REFERENCE_PLANES` - every plane it makes has normal +Y - came in on the front (-Y)
side facing inward and upside down. `ROTATE_ELEMENTS_ABOUT_AXIS` was refused by Revit (*"Can't rotate
element into this position"*); a rolled-back probe setting `IsWorkPlaneFlipped = true` put it right. Version
2 of `FLIP_ELEMENTS` could not, so the owner flipped it by hand.

**What changed.** [`flip-elements`](../../brain/fragments/flip-elements/fragment.yaml) version 3: a new
optional `flipWorkPlane` (absent = false, version 2's run). Each family instance handed in is asked
`CanFlipWorkPlane`; where true its `IsWorkPlaneFlipped` is toggled, and after one regeneration the flag, its
`FacingOrientation` and its bounding box are read back against what they were - one line each in
`workPlaneFlips`. One that cannot is named in `cannotFlipWorkPlane` and left. A throw is not caught, so the
whole call rolls back.

**What is done and what is not.** It compiles for 2020 and 2027 (`tools/check-fragments-compile.py`,
2026-10-24), and `CanFlipWorkPlane` and `IsWorkPlaneFlipped` are in every release's shipped RevitAPI.dll
2020 to 2027. **Nothing here has run in Revit.** The card is DRAFT until JB0 and JB1 pass and the owner
signs; version 2's proof is kept on the card as a record and is stale.

**The family.** A scratch family, never the owner's: *Heron JB Flip.rfa* in `%TEMP%\heron-work\group-jb`,
made from Revit 2020's *Metric Generic Model.rft* by `CREATE_FAMILY_DOCUMENT`. In it, with PROVEN tools: a
front reference plane made by `CREATE_REFERENCE_PLANES` at Y -300 (normal +Y, the wrong way for a part on
the front); and a scratch nested part *Heron JB Part.rfa*, Work Plane-Based = yes **and Always Vertical = no** (`SET_FAMILY_SETTINGS work plane-based=yes; always vertical=no` - the template's default is Always Vertical Yes, and an Always Vertical part stays level on a vertical plane, so Revit will not flip its work plane: [row 5b-1883](../fragment-issues/row-5b-1883.md), added 2026-11-20), one extrusion that stands
44 mm out of its work plane and runs 0 to 150 mm up it - so a wrong flip shows in Y and Z both - loaded with
`LOAD_FAMILY` and placed with `PLACE_NESTED_FAMILY` on that plane. Read its box with `REPORT_BOUNDING_BOX`
before each run. Every row is run once rolled back first.

| # | Run | Look for |
|---|---|---|
| ~~**JB0**~~ | Negative FIRST. The nested part and the extrusion of the host handed in, `flipWorkPlane` left out… — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | `flipped` 0, `workPlaneFlips` empty, the part's id in `cannotFlip` and the extrusion's in… |
| **JB1** | *Positive.* The nested part, `flipWorkPlane=true`, `flipHand=false`, `flipFacing=false` | `flipped` 1, one line in `workPlaneFlips`: *"not flipped -> flipped"*, the facing reversed against its *was*, and the box moved to the front of the plane - Y from about -344 to -300, Z from 0 to 150, against the *was* on the other side. **Read back:** `REPORT_BOUNDING_BOX` on the part agrees with the line, and it stands the right way up in 3D. **FAIL:** the box where it was, or a line saying the flip did NOT take **NOT HELD 2026-11-20 on Revit 2020 (build 20191106_1200, add-in 0.2.0.0), *Heron JB Flip.rfa* with *Heron JB Part.rfa* nested on plane `JB Front` (Y -300) as this group's arrangement says (made with PROVEN tools; the part saved by the owner), plus a host extrusion 3485, for issue [#902](https://github.com/Ajmalpshaik/Heron-AI/issues/902), rolled back - the arrangement did not come out as written:** the part lies FLAT (box 100 x 150 x 44 mm from (-50, -300, 0); Heron's picture shows it flat) although its Work Plane reads *"Reference Plane : JB Front"* and the plane faces Y. `flipWorkPlane=true` - flipped 0, `cannotFlipWorkPlane` *"Heron JB Part 3481 ('Heron JB Part') - it cannot flip its work plane (not work-plane-based, or Revit will not flip it here)"*. **Cause found the same evening by a rolled-back probe:** the part is *"Always Vertical Yes"* (`Metric Generic Model.rft`'s default) - Revit hosts it on JB Front and keeps it level, so it has no work plane to flip. **The arrangement above needs `SET_FAMILY_SETTINGS always vertical=no` on the part before it is saved**; JB1 to JB3 wait for that ([row 5b-1883](../fragment-issues/row-5b-1883.md)). **Reconciled 2026-12-03 (R1, a cloud session, no Revit; issue [#902](https://github.com/Ajmalpshaik/Heron-AI/issues/902)) - RE-RUN ON THE NEW VERSION, not struck:** `FLIP_ELEMENTS` is PROVEN version 4 (2026-11-26, *Night Rig 1126*, Revit 2020); its proof ran `flipWorkPlane` false (`workPlaneFlips` 0, `cannotFlipWorkPlane` 0), so the work-plane flip this row exists for is still unseen. Run it on version 4. |
| **JB2** | *Back again.* JB1 kept, then the same call again | `workPlaneFlips` *"flipped -> not flipped"*, the box back to JB0's numbers |
| **JB3** | *One that cannot.* A family instance whose `CanFlipWorkPlane` reads false - which instance in a family does so on 2020 is not known; a door hosted in a wall of a scratch project is one to try - `flipWorkPlane=true` | Named in `cannotFlipWorkPlane`, its id in `cannotFlip`, `flipped` 0, nothing moved, no exception. If no such instance can be found, say so here; nothing in the row changes to make it pass |
| ~~**JB4**~~ | The signature, on the owner's word only, after JB0 and JB1 — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | `python brain/heron_validate.py accept flip-elements --by "Ajmal PS"` Struck 2026-11-13… |

A row that fails stays open; nothing in a row changes to make it pass. The 44 mm and 150 mm are the scratch
part's own sizes: if it is built otherwise, JB1's numbers are its sizes, read off JB0's box.

**Written back 2026-11-12, read in a cloud container (no Revit) - nothing was run here.** Since this group was
written: `FLIP_ELEMENTS` reads PROVEN on its card, at version 3 - its `proof` block is signed by Ajmal PS, 2026-11-02,
on P1102 MEP (21,446 elements), Revit 2020, session 59096. So where this page calls a card named here DRAFT, or says
nothing has run in Revit, that was true when it was written and is out of date as a statement about the card. Whether
JB0 to JB4 were what that proof ran is NOT sorted here: for the owner.

### Ready to run (2026-12-09)

*Written by session J2, a cloud session with no Revit - **nothing below has run**. For issue [#902](https://github.com/Ajmalpshaik/Heron-AI/issues/902). Before any change: Changes on at the ribbon, and **Ask to Keep ON** in Heron's Settings, so Revit asks Keep or Discard (D-126) - **Discard** is the roll-back. Scratch copies only. Write each result into its row above - date, Revit release, model, what came back. Nothing here is signed.*

Revit 2020, *Heron JB Flip.rfa* open, built as this group's arrangement says - the nested *Heron JB Part* set **Always Vertical = no** before it was saved (row 5b-1883). Read its box first: select the part and type *"report the bounding box of this element"*.

1. **JB1** - select the nested part, type *"flip this part's work plane only - do not flip hand or facing"*. **Look at:** the answer's `workPlaneFlips` line and the part in 3D. **Pass:** flipped 1, *"not flipped -> flipped"*, the box now on the front of JB Front (Y about -344 to -300), standing upright. **Fail:** flipped 0, the part in `cannotFlipWorkPlane`, or the box unchanged. Press **Keep** (JB2 needs it).
2. **JB2** - same part, the same sentence again. **Pass:** *"flipped -> not flipped"*, the box back where JB1 started. Then **Discard**.
3. **JB3** - in a scratch project, select one door hosted in a wall, type *"flip this door's work plane"*. **Pass:** named in `cannotFlipWorkPlane`, flipped 0, nothing moved, no error. If no instance reads `CanFlipWorkPlane` false, write that here - the row does not change to pass.
**Written in a cloud session, no Revit - nothing here has run.** `FLIP_ELEMENTS` is PROVEN v4 on Revit 2020
(Night Rig 1126), so `batch-prove` answers ALREADY and no job file is written; its proof ran
`flipWorkPlane` false, so these rows are still the first look at the work-plane flip. Make **Heron JB Flip.rfa**
as above on Revit 2020 - **with `always vertical=no` on Heron JB Part before it is saved** (row 5b-1883).
Before each row: *"Report the bounding box of the nested Heron JB Part."*

- **JB1:** select the nested part. *"Flip the work plane of the selected part - do not flip hand or facing."*
  Press **Discard** first and check nothing moved; then again and **Keep**. **Pass:** flipped 1, one
  `workPlaneFlips` line *"not flipped -> flipped"*, the box now Y about -344 to -300, Z 0 to 150, the part the
  right way up in 3D. **Fail:** the box where it was, or `cannotFlipWorkPlane` naming the part.
- **JB2:** with JB1 kept, the same sentence again, **Keep**. **Pass:** *"flipped -> not flipped"*, the box
  back to its first numbers.
- **JB3:** a scratch project with a door hosted in a wall (a sample's copy), the door selected, the same
  sentence. **Pass:** named in `cannotFlipWorkPlane`, flipped 0, nothing moved, no error. If the door CAN flip,
  write that here - JB3 then needs another instance; nothing in the row changes to make it pass.
