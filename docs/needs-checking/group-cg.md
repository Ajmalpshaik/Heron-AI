# Needs checking — Group CG

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone.
> **The register's rules, and every group's place in it, are on that page.** A new row for this group
> goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads
> it back into the register for every tool that reads the register.

## Group CG - sprinkler layout from the model: the rooms read, the heads placed, and their height (2026-10-06)

**Tracked as GitHub issue [#1004](https://github.com/Ajmalpshaik/Heron-AI/issues/1004) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Matched to the recorded proofs, 2026-12-03 (session R4, a cloud session with no Revit; issue #1004).** Struck: none. Still owed: CG1 - CG7. `report-sprinkler-layout-spaces` is PROVEN at version 1 (signed 2026-10-21, MEP Night Test, **Revit 2020**, session 68704): a read of one real space (outline, ceilings, six heads), with its negative proved by tracking three different inputs (D-53) because, the proof says, the read "cannot come back empty". The Revit 2024 and 2027 halves, CG4 to CG7 (the panel and the placing) and the owner's L-shaped test copy were not run. Each item below was read against the proof block on its card as `main` holds it; nothing was run again and nothing was signed. An item is struck only where a recorded run on a named model ran its own case, positive and negative, on the release it asks.

**Built 2026-10-06 from [docs/47](../47-sprinkler-layout-from-the-model.md) and
[its plan](../work-notes/plans/sprinkler-layout-2026-10-06.md). REPORT_SPRINKLER_LAYOUT_SPACES is DRAFT
and compiles on Revit 2020, 2024 and 2027; nothing below has run in Revit.** The read's arrangement is
in [`tools/jobs/report-sprinkler-layout-spaces-2026-10-06.yaml`](../../tools/jobs/report-sprinkler-layout-spaces-2026-10-06.yaml),
read back with `python tools/batch-prove.py <file> --dry-run`. **The model is the owner's to name, on a
TEST COPY**: an L-shaped office Space with a room-bounding column and a ceiling, a store Space with one
sprinkler in it, both on a level that is **not at zero**, with the project base point moved, and one
level-based sprinkler family loaded. CG1 to CG3 read only; **CG4 to CG7 place heads** and need the
Changes switch on.

| # | Run | Look for |
|---|---|---|
| **CG1** | **REPORT_SPRINKLER_LAYOUT_SPACES, the positive** - the office and the store selected, `spaces` `*` | Both rooms in `layoutJson`; the office's `outline` drawn over the plan matches its boundary to the millimetre, `holes` holds the column, `area_m2` the schedule's Area; `ceilings` the office's ceiling at its Height Offset From Level; the store's head in `sprinklers` even though it sits above the Space's upper limit **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #1004) - still owed.** The proof's positive read one space on Revit 2020 (`layoutJson` with outline, ceilings and heads). Not run: this item's L-shaped office with a column hole, the outline against the plan to the millimetre, the store head above the Space's upper limit, and Revit 2024 and 2027. |
| **CG2** | **The D-30 negative** - `spaces` set to an id that matches nothing; then nothing selected and `*` | No room, `spaceCount` 0 and a finding naming the id; then no room and a finding saying to select the rooms **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #1004) - still owed.** Not struck: the proof's negative was tracking (D-53), and says no arrangement makes the answer empty. This item's expectation - an id that matches nothing gives `spaceCount` 0 and a finding naming it - was not run, so whether the card can come back empty is itself unanswered. |
| **CG3** | **The two elevations** - the same read on the level not at zero | Write down `level_elevation_m`, `level_project_elevation_m`, and the store head's `z` and `offset_m`. **Which elevation plus the offset gives the z** is the answer FRAGMENT-ISSUES 5b-340 waits on **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #1004) - still owed.** The proof's level was at 3.8 m with the same project elevation (`level_elevation_m` 3.8, `level_project_elevation_m` 3.8), so it did not separate the two elevations. Row 5b-340 waits on this reading. |
| **CG4** | **The whole flow** - "place sprinklers in these rooms" in a chat, the office and the store selected | The Sprinkler Layout panel opens; the store is shown with its head and not laid out; after the type, the deflector distance, the office's class, ceiling and angle, and the limits are given, Preview draws the office's heads all OK **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #1004) - still owed.** Nothing recorded. |
| **CG5** | **Apply with the Changes switch OFF** | Nothing placed; the page says the switch is off and where it is; Revit's undo list has no new entry **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #1004) - still owed.** Nothing recorded. |
| **CG6** | **Apply with the switch ON - the height** | One undo entry; the read-back finds every head in the office; **each head's height in Revit equals the height asked** (level + ceiling - deflector). If every head is one level's elevation too high or too low, the read-back says CHECK and the z question (5b-340) is answered the other way - undo, and record it **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #1004) - still owed.** Nothing recorded. |
| **CG7** | **The deflector** - one placed head opened in its family | Is the family's insertion point its deflector? If not, `ceiling - deflector` puts the wrong point at that height and the read-back still passes - write down the offset to add **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #1004) - still owed.** Nothing recorded. |

**Then sign** REPORT_SPRINKLER_LAYOUT_SPACES on CG1 and CG2. It also needs **one store row** on the
owner's PC before a chat can route to it there (`python tools/check-routing.py` rebuilds the store when
its count disagrees with the cards).

**Written back 2026-11-12, read in a cloud container (no Revit) - nothing was run here.** Since this group was
written: `REPORT_SPRINKLER_LAYOUT_SPACES` reads PROVEN on its card, at version 1 - its `proof` block is signed by
Ajmal PS, 2026-10-21, on MEP Night Test, Revit 2020, session 68704. So where this page calls a card named here DRAFT,
or says nothing has run in Revit, that was true when it was written and is out of date as a statement about the card.
Whether CG1 to CG7 were what that proof ran is NOT sorted here: for the owner.

### Ready to run (2026-12-09)

*Written by session J2, a cloud session with no Revit - **nothing below has run**. For issue [#904](https://github.com/Ajmalpshaik/Heron-AI/issues/904). Before any change: Changes on at the ribbon, and **Ask to Keep ON** in Heron's Settings, so Revit asks Keep or Discard (D-126) - **Discard** is the roll-back. Scratch copies only. Write each result into its row above - date, Revit release, model, what came back. Nothing here is signed.*

The owner's L-shaped office test copy this group describes, on a level **not at zero** (and not equal to its project elevation - check Level's Elevation against the level head with the project base point moved), Revit 2024. Row 5b-340 waits on CG3; row 5b-180 asks the same two elevations of a survey-based model (issue #904's own block).

1. **CG3** - select the office and the store spaces, *"read the sprinkler layout of these spaces"*. **Write down** `level_elevation_m`, `level_project_elevation_m`, the store head's `z` and `offset_m`. **The answer:** which of the two elevations plus `offset_m` equals `z`. **Fail to arrange:** both elevations equal - the run cannot answer; move the base point and run again.
2. **CG6** - *"place sprinklers in these rooms"*, fill the panel, Apply with Changes on. **Look at:** one head's Elevation in Properties against level + ceiling - deflector. **Pass:** one undo entry and every head at the asked height. **Fail:** every head one level's elevation too high or low - the read-back says CHECK; Ctrl+Z and record it (the z question then answers the other way).

Written by session J15 in a cloud session with no Revit. **Nothing here has run.** The test copy this group names (L-shaped office with a column and ceiling, a store with one head, level not at zero, base point moved).

- **CG1 to CG3, Revit 2024 and 2027 - job files.** Type the FILL IN values (the copy's title, the two Space ids), then `python tools/batch-prove.py tools/jobs/j15-1004-release-2024-2026-12-09.yaml --release 2024 --only report-sprinkler-layout-spaces --dry-run`, then with `--session <pid>` and no `--dry-run`. On 2027, the same with `j15-1004-release-2027-2026-12-09.yaml --release 2027`. The card is PROVEN on 2020, so each run writes `report-sprinkler-layout-spaces@<release>`. **Pass:** CG1's outline, hole, ceiling and store head as the row says; CG2's negative `spaceCount` 0 with a finding naming the id. **CG3:** write down `level_elevation_m`, `level_project_elevation_m`, the head's `z` and `offset_m`.
- **CG2's second half - in a chat.** Select nothing. Type: *"Read the sprinkler layout of the selected rooms."* **Pass:** no room, a finding saying to select the rooms.
- **CG4 to CG6 - in a chat, Changes on.** Select the office and the store. Type: *"Place sprinklers in these rooms."* Answer the panel (type, deflector distance, office class, ceiling, angle, limits), press Preview - **pass:** all OK, the store shown with its head and not laid out. CG5: turn **Changes off** in Settings, press Apply - nothing placed, the page names the switch, no new undo entry. CG6: Changes on, Apply - one undo entry; select one head, its Elevation from Level = level + ceiling - deflector. **Fail:** heads one level's elevation off (then Ctrl+Z and record against 5b-340).
- **CG7 - a look in Revit.** Edit Family on one placed head. **Pass:** the insertion point is the deflector. **Fail:** it is not - write down the offset.
