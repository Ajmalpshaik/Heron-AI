# Revit 2024 results waiting for their check pages - 2026-12-27

**Why they are here.** Their group pages were being changed by open pull request #2360 when they were
written. **Move each row into its page once that has merged, then delete this note.** Main `7e257f02e`,
scratch projects. No proof: nothing is signed or promoted.

| ID | Page | Result | Left |
|---|---|---|---|
| DK4 | [DK](../../needs-checking/group-dk.md) | **Part, PASS.** A grid drawn 0.020 degrees off was straightened and read back | a reference plane - NOT RUN, the plane tool takes distances from a datum so no slanted plane was made |
| DK6 | [DK](../../needs-checking/group-dk.md) | **PASS.** Five sketch lines of a floor: NOTHING CHANGED, each *left alone - a line inside a sketch - change it in sketch mode* | - |
| LY5 | [LY](../../needs-checking/group-ly.md) | **Part, PASS.** A wall handed to `SET_FRAMING_END_EXTENSION`: REFUSED, *not structural framing* | the rest of the row |

Also found that evening and already recorded by another session: a family export whose name matches
nothing gives no sentence ([issue #2377](https://github.com/Ajmalpshaik/Heron-AI/issues/2377), row 5b-2440).

## Two things with no row to sit in

- **`PLACE_ROOMS`' refused point cannot be shown on Revit 2024:** Revit takes a far point, and a second
  room in one enclosed area.
- **No worksharing row can be run yet.** No scratch model here is workshared and Heron cannot turn it
  on. It needs one click by the owner on a scratch project.
