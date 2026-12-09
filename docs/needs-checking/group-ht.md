# Needs checking — Group HT

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-10-19 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads it, so a row here is seen
> exactly as it was seen there.

## Group HT - FLIP_ELEMENTS v2: a flipped door's From and To Room follow its swing (2026-10-19)

**Tracked as GitHub issue [#995](https://github.com/Ajmalpshaik/Heron-AI/issues/995) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Reconciled 2026-12-03 (session R1, R1, a cloud session, no Revit; issue [#904](https://github.com/Ajmalpshaik/Heron-AI/issues/904))).** `FLIP_ELEMENTS` moved from version 3 to PROVEN version 4 (2026-11-26, *Night Rig 1126*, Revit 2020). Its proof flipped 40 and swapped no door (`roomsSwapped` 0, `fromToRoomOnly` false), so HT1 to HT4 - the From and To Room swap and its negatives - are still owed, now on version 4.

From [row 5b-1242](../fragment-issues/section-5b-rows-1226-1250.md). On Revit 2020, in the owner's
'Kerala house design', five doors flipped with `FLIP_ELEMENTS flipFacing=true` swung into the right
rooms, but `get_ToRoom` still named the hall: Revit does not swap From and To Room on a facing flip.

**What changed.** `flip-elements` version 2: after a facing flip each **door** is read on the last
phase, and `FlipFromToRoom` is called only when the room a short way out along its facing is its From
Room and the room behind is its To Room. Each swap is read back and named in `roomsSwapped`; every door
or window checked and not swapped is named in `roomsLeft` with why. A window is never swapped. The new
optional `fromToRoomOnly` flips nothing and does the same check on every door handed in - for doors
already wrong.

**What is done and what is not.** It compiles for 2020 to 2027 (`tools/check-fragments-compile.py`).
**Nothing here has run in Revit.** The card is DRAFT until HT1 and HT2 pass and the owner signs; version
1's proof is kept on the card as a record and is stale. Run on a **scratch copy** of the model - never
the working one - with rooms placed and enclosed, on the last phase. Note each door's From Room and To
Room in Properties before each run.

| # | Run | Look for |
|---|---|---|
| **HT1** | *Positive.* One door with a room on both sides, `flipFacing=true`, `flipHand=false` | `flipped` 1, the door swings into the other room on the plan, and `roomsSwapped` one line naming From -> To before and after. **Read back:** To Room in Properties is the room it now swings into; `REPORT_DOOR_ROOM_LINKS` on it finds no disagreement. **FAIL:** To Room still the old room, or `roomsSwapped` empty |
| **HT2** | *Negative.* One door with no room on either side (a wall with no rooms placed), `flipFacing=true` | `flipped` 1, `roomsSwapped` empty, `roomsLeft` one line *"no room on either side, so nothing was swapped"*. From and To Room still blank. **FAIL:** any line in `roomsSwapped` |
| **HT3** | *The owner's five doors.* On the 'Kerala house design', select doors 345958, 345961, 345964, 345968, 345970; `fromToRoomOnly=true` | `flipped` 0, no door moves on the plan, five lines in `roomsSwapped` (Living and Dining no longer the To Room). Then `REPORT_DOOR_ROOM_LINKS` on the same doors: 0 disagreements. Run it once rolled back first; keep it only after that reads right |
| **HT4** | *A door already right.* A door whose To Room already matches its swing, `fromToRoomOnly=true` | `roomsSwapped` empty, `roomsLeft` *"already right"*. Nothing changes in Properties |

**Then sign** `flip-elements` on HT1 and HT2. HT3 is the owner's real job and HT4 the case
`tests/cases.yaml` names beside them.

### Ready to run (2026-12-09)

*Written by session J2, a cloud session with no Revit - **nothing below has run**. For issue [#904](https://github.com/Ajmalpshaik/Heron-AI/issues/904). Before any change: Changes on at the ribbon, and **Ask to Keep ON** in Heron's Settings, so Revit asks Keep or Discard (D-126) - **Discard** is the roll-back. Scratch copies only. Write each result into its row above - date, Revit release, model, what came back. Nothing here is signed.*

Revit 2020, a **scratch copy** of the *Kerala house design* (HT3's doors are its ids) with rooms placed and enclosed, the last phase active. Before each run note each door's From Room and To Room in Properties. `FLIP_ELEMENTS` is PROVEN v4 - run in the chat.

1. **HT2 (negative first)** - select a door in a wall with no rooms either side, *"flip this door's facing"*. **Pass:** flipped 1, `roomsSwapped` empty, `roomsLeft` *"no room on either side"*. **Discard**.
2. **HT1** - a door with a room both sides, *"flip this door's facing"*. **Look at:** the plan swing and To Room in Properties. **Pass:** `roomsSwapped` one line From -> To, To Room is the room it now swings into; *"check these doors' room links"* finds no disagreement. **Discard**.
3. **HT3** - select doors 345958, 345961, 345964, 345968, 345970, *"fix these doors' From and To Room only, do not flip them"*. **Pass:** flipped 0, no door moves, five lines in `roomsSwapped`; the room-link check then 0 disagreements. **Discard** first time; Keep only after it reads right.
4. **HT4** - a door already right, the HT3 sentence. **Pass:** `roomsSwapped` empty, `roomsLeft` *"already right"*.

Prepared by session J12 in a cloud session with no Revit - nothing here has run, nothing is struck.

`flip-elements` is PROVEN at version 4 (2026-11-26, Night Rig 1126, Revit 2020), and that proof swapped no
door, so HT1 to HT4 are checks on a PROVEN card: `batch-prove` refuses it (`ALREADY`), and no job file is
the route. Each is one chat sentence on a **scratch copy**, Revit 2020, rooms placed and enclosed, the view
on the last phase. **Ask to Keep ON**, and press **Discard** for HT1, HT2 and HT4 - Revit's Undo takes back
anything kept by mistake. Before each, write down the door's From Room and To Room from Properties.

1. **HT1.** Select one door with a room on both sides. Type: *"flip the facing of the selected door"*.
   Look at: the reply's `outcome:` line, `flipped`, `roomsSwapped`; the plan; the door's To Room in
   Properties while the Keep box is open. Then *"check the selected door's From and To Room against its swing"*.
   **PASS:** `flipped` 1, the door swings into the other room, one `roomsSwapped` line naming From -> To
   before and after, To Room is the room it now swings into, and the door-room check finds no disagreement.
   **FAIL:** To Room still the old room, or `roomsSwapped` empty. Discard.
2. **HT2.** Select one door in a wall with no room on either side. Type the HT1 sentence.
   **PASS:** `flipped` 1, `roomsSwapped` empty, `roomsLeft` *"no room on either side, so nothing was
   swapped"*, From and To Room still blank. **FAIL:** any line in `roomsSwapped`. Discard.
3. **HT3.** On a scratch copy of 'Kerala house design', select doors 345958, 345961, 345964, 345968,
   345970. Type: *"swap the From and To Room of the selected doors to match their swing, without flipping them"*
   (it must reach `fromToRoomOnly=true`). **PASS:** `flipped` 0, no door moves, five `roomsSwapped` lines,
   Living and Dining no longer the To Room; then the door-room check on the same five finds 0
   disagreements. Discard the first time; keep it only after it reads right. **FAIL:** a door moves, or
   fewer than five swapped with no reason in `roomsLeft`.
4. **HT4.** Select a door whose To Room already matches its swing. Type the HT3 sentence.
   **PASS:** `roomsSwapped` empty, `roomsLeft` *"already right"*, nothing changes in Properties.
   **FAIL:** any swap. Discard.

No signature is owed: the card is already PROVEN. A FAIL is recorded in this file and as a GitHub issue (D-187).
