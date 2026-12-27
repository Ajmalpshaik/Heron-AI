# Needs checking — Group SC

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-12-03 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group SC - a device in the ceiling void counts in the room below: FILTER_ELEMENTS_IN_ROOM, CHECK_ROOM_MEP_COMPLETENESS and COUNT_BY_SPATIAL_CONTAINER - BUILT, NOT RUN IN REVIT (2026-12-03)

**Tracked as GitHub issue [#995](https://github.com/Ajmalpshaik/Heron-AI/issues/995) since 2026-12-03** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Written back 2026-12-27, read on the card files - nothing was run in Revit.** Today:
`filter-elements-in-room` DRAFT, version 4; `check-room-mep-completeness` PROVEN, version 3;
`count-by-spatial-container` DRAFT, version 6. Where this page gives a card named here another status or
version, that was true when it was written. No check is struck by this: a card's proof is one recorded run,
and each row asks its own.

**Why:** [D-234](../decisions/D-234.md), the owner's answer on issue [#923](https://github.com/Ajmalpshaik/Heron-AI/issues/923)
(row [5b-175](../fragment-issues-archive/reading-defects-5b-151-175.md#row-5b-175), Q3) and issue
[#1457](https://github.com/Ajmalpshaik/Heron-AI/issues/1457) (row [5b-2057](../fragment-issues/row-5b-2057.md)): a
ceiling-void device counts as in the room below - plan position at the room's own height, on its own storey. Built in
a cloud container with no Revit (session B11): [`filter-elements-in-room`](../../brain/fragments/filter-elements-in-room/fragment.yaml)
version 3, [`check-room-mep-completeness`](../../brain/fragments/check-room-mep-completeness/fragment.yaml) version 3 and
[`count-by-spatial-container`](../../brain/fragments/count-by-spatial-container/fragment.yaml) version 4 now ask the plan
test at the mid-height of the room's own box, and the top of its storey is the larger of the next storey level up and
the room's own top. All three were PROVEN and are DRAFT until this group is run. They compile on 2020 to 2027
(`tools/check-fragments-compile.py`, 2026-12-03); the rule is held as text by `tests/test_ceiling_void_room.py`.
**Nothing here has run in Revit.**

**Where:** Revit 2020 for SC1 to SC3 (any release for SC4 to SC6), the add-in from `main` once this merges
(`python tools/heron-ready.py`). SC1 to SC3: a **fresh scratch copy** of Revit 2020's `rme_advanced_sample_project.rvt`
in `%TEMP%\heron-work` - the model row 5b-2057 met, never the owner's own. SC4 to SC6: a scratch model like
[AJ5](group-aj.md)'s. Every step is a read; nothing is changed.

| ID | Do this | Pass looks like |
|---|---|---|
| **SC1** | *The look issue #1457 asked for (Q10), by hand, read only.* On the scratch copy, Level 1: make an Air Terminal schedule with **Room: Name** and **Space: Name**, and count how many terminals show a room. Then pick 2 or 3 air terminals and 2 of their rooms; for each note the terminal's elevation (its Offset from Level 1) and the room's **Upper Limit** and **Limit Offset** | Recorded, side by side: how many of the 98 show a room and a space, and for each terminal picked whether it sits **above** its room's top. This is the evidence for which answer row 5b-2057 should give - nothing passes or fails here, it is written down |
| ~~**SC2**~~ | The 98 Air Terminals on Level 1 (`filter-elements-by-category category="Air Terminals" levelId="Level 1"`), then `count-by-spatial-container containerKind=room includeLinks=false` | The terminals in a ceiling void counted in the room below them - near `assign-location-data`'s 97 (row 5b-2057), not 4 - and a finding *"N element(s) sat above their room's volume - in the ceiling void - and were counted in the room below them"*. Write down the count, the finding and how many are *(in no room)*. **FAIL:** still 4, or a terminal counted in a room on another storey **Run 2026-12-04 night (Revit 2020 build 20191106_1200, Heron session 17256, add-in 0.4.0.0 built from main 0e055742, the owner's laptop; *Night Rig 1126*, the scratch copy of `rme_advanced_sample_project.rvt` made 2026-11-26, not a fresh one; read only) - PASSED.** `filter-elements-by-category categories="Air Terminals" levelId="Level 1"`: 98. `count-by-spatial-container containerKind=room includeLinks=false` (version 4): *"98 element(s) counted by room: 98 landed in one, 0 did not"*, `aboveItsVolume` 98, `otherStoreyOnly` 0, and finding 25 *"98 element(s) sat above their room's volume - in the ceiling void - and were counted in the room below them, on its storey (version 4, row 5b-2057)"*. 98 rather than 97: one more than `assign-location-data`, not looked into. Output `%TEMP%\heron-work\night-1203\sc2.txt`. Finding 1 still says *"(version 3)"* for the geometric test - wording, not recorded as a defect. |
| ~~**SC3**~~ | *Negative, the same 98.* `count-by-spatial-container containerKind=space` | *"98 landed in one, 0 did not"*, the same as before this change - spaces reach up to the level above, so nothing moves. **FAIL:** fewer than 98 **Run 2026-12-04 night (Revit 2020 build 20191106_1200, Heron session 17256, add-in 0.4.0.0 built from main 0e055742, the owner's laptop; *Night Rig 1126*; read only) - PASSED.** The same 98 with `containerKind=space`: *"98 element(s) counted by space: 98 landed in one, 0 did not"*. |
| **SC4** | AJ5 again: one room whose **Upper Limit stops at the ceiling** (Limit Offset 2700), and one **air terminal** (a point-based device, never a duct) in plan of it with its insertion point at 3000 mm, below the next storey level. Run `filter-elements-in-room` (that room), `check-room-mep-completeness` (a rule wanting one Air Terminal) and `count-by-spatial-container` (room) | All three say IN: the filter puts it in `elements` and `inCeilingVoid`; the check does not report the room short and its findings say 1 device came from the ceiling void; the count puts it in the room. **FAIL:** any of the three leaves it out - AJ5's first pass |
| **SC5** | *Negative.* Move the air terminal straight up onto the storey above - its insertion point at or above the next storey level, still in plan of the room - and run the three again. Then put it **below** the room's floor and run the filter and the check again | Above: the filter puts it in `outside`, the check reports *"short of: Air Terminals (0 of 1)"*, the count does not count it in this room. Below the floor: outside, and short. **FAIL:** counted in either time |
| ~~**SC6**~~ | Write, once SC4 and SC5 pass: a proof for each of the three cards with SC4 as its positive case and SC5 as its negative - for `check-room-mep-completeness` with air terminals handed in, never ducts - signed by the owner; then promote each | `filter-elements-in-room` and `check-room-mep-completeness` PROVEN at version 3, `count-by-spatial-container` PROVEN at version 4 **Note 2026-12-04 night:** the three cards were signed tonight on their plain D-30 pairs, not on SC4 and SC5 - `filter-elements-in-room` and `count-by-spatial-container` on Snowdon Towers (Revit 2024, commit 5952089f0), `check-room-mep-completeness` on Snowdon Towers' L2 rooms with Furniture as the devices (Revit 2024 build 24.3.60.12, Heron session 14440, add-in 0.4.0.0 built from main 0e055742, the owner's laptop: rule *Studio Unit* wants 100 Furniture - `shortRooms` [829712, 829715]; rule *ZZZ NO SUCH ROOM* - `shortRooms` 0; run record `brain/proof-drafts/runs/check-room-mep-completeness.json`). Signed as Ajmal PS on his standing word *"If it is proven, you can sign it"* (2026-12-03). **None of those runs had a device in a ceiling void** (`countedFromVoid` empty), so the signatures do not cover D-234's case: SC4 and SC5 are still owed before the owner promotes them, if he wants the promotion to mean the ceiling-void rule held. **OBSOLETE 2026-12-09 (A36, a cloud session, no Revit) - superseded, not passed. All three cards are PROVEN on main: `filter-elements-in-room` version 3 (proof 2026-12-03), `check-room-mep-completeness` version 3 (2026-12-04) and `count-by-spatial-container` now version 5 (2026-12-05, Snowdon Towers Sample HVAC) - see each card's `proof:` block. None of those proofs had a device in a ceiling void, so D-234's case stays owed as SC4 and SC5.** |
