# Revit 2024 results waiting for their check pages - 2026-12-27

**Why they are here.** Their group pages were being changed by open pull request #2360 when they were
written. **Move each row into its page once that has merged, then delete this note.** Main `7e257f02e`,
scratch projects. No proof: nothing is signed or promoted.

| ID | Page | Result | Left |
|---|---|---|---|
| DK4 | [DK](../../needs-checking/group-dk.md) | **Part, PASS.** A grid drawn 0.020 degrees off was straightened and read back | a reference plane - NOT RUN, the plane tool takes distances from a datum so no slanted plane was made |
| DK6 | [DK](../../needs-checking/group-dk.md) | **PASS.** Five sketch lines of a floor: NOTHING CHANGED, each *left alone - a line inside a sketch - change it in sketch mode* | - |
| LY5 | [LY](../../needs-checking/group-ly.md) | **Part, PASS.** A wall handed to `SET_FRAMING_END_EXTENSION`: REFUSED, *not structural framing* | the rest of the row |
| AP7 | [AP](../../needs-checking/group-ap.md) | **PASS.** `Spacing` on a duplicated curtain wall type: ambiguous, both names given, 0 written | - |
| UC13 | [UC](../../needs-checking/group-uc.md) | **Part, PASS.** Six transfer tools between two scratch projects: 2 view filters copied and a second run said all 4 were already here; line styles and *Hidden* left as they were and said; object styles for Walls, made different first, copied and read back (projection 7 to 2, cut 9 to 5, material); schedules and templates copied; an unknown source project REFUSED naming the open ones; no match REFUSED | material clash with contents, shared parameters - NOT RUN |
| UC13 | [UC](../../needs-checking/group-uc.md) | **FAIL**, drafting views and legends: each arrives twice, and for the drafting view the one the reply names is empty while the other holds the lines. A repair is running on `session/VIEWX-20261227`, which writes the row and the issue | the repair, then this again |

Also found that evening and already recorded by another session: a family export whose name matches
nothing gives no sentence ([issue #2377](https://github.com/Ajmalpshaik/Heron-AI/issues/2377), row 5b-2440).

## Two things with no row to sit in

- **`PLACE_ROOMS`' refused point cannot be shown on Revit 2024:** Revit takes a far point, and a second
  room in one enclosed area.
- **No worksharing row can be run yet.** No scratch model here is workshared and Heron cannot turn it
  on. It needs one click by the owner on a scratch project.
