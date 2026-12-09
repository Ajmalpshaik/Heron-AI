# Needs checking — Group CE

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone.
> **The register's rules, and every group's place in it, are on that page.** A new row for this group
> goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads
> it back into the register for every tool that reads the register.

## Group CE - sprinkler hydraulics from the model: the network read, the K-factors, and the solve (2026-10-04)

**Tracked as GitHub issue [#1004](https://github.com/Ajmalpshaik/Heron-AI/issues/1004) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Matched to the recorded proofs, 2026-12-03 (session R4, a cloud session with no Revit; issue #1004).** Struck: none. Re-run on the card's current version: CE1, CE2, CE8. Still owed: CE3 - CE7, CE9, CE10. `report-sprinkler-network` moved on from the DRAFT version 1 these rows were written for: it was PROVEN at version 1 (2026-11-02), went back to DRAFT at version 2 (row 5b-1910, [Group PA](group-pa.md), PA1 and PA2 are struck) and is PROVEN at **version 3** (signed 2026-11-26, P1102 MEP, 21,446 elements, **Revit 2020**, session 32484): positive `systemName` *Fire Protection Wet 1*, `elementCount` 29; negative `systemName` *ZZZ No Such System*, `elementCount 0`, `system` null, both read-only. Each item below was read against the proof block on its card as `main` holds it; nothing was run again and nothing was signed. An item is struck only where a recorded run on a named model ran its own case, positive and negative, on the release it asks.

**Built 2026-10-04 from [docs/46](../46-sprinkler-hydraulics-from-the-model.md) and
[its plan](../work-notes/plans/sprinkler-panel-2026-10-04.md). REPORT_SPRINKLER_NETWORK was DRAFT and
compiled on Revit 2020, 2024 and 2027 when this was written (it is PROVEN version 3 now - see the note above); nothing below had run in Revit then.** The read's arrangement is in
[`tools/jobs/report-sprinkler-network-2026-10-04.yaml`](../../tools/jobs/report-sprinkler-network-2026-10-04.yaml),
read back with `python tools/batch-prove.py <file> --dry-run`. **The model is the owner's to name**: one
wet sprinkler system with its alarm valve as base equipment, and a domestic water system beside it that
shares no pipe. Every case reads only; nothing in this group writes to Revit.

| # | Run | Look for |
|---|---|---|
| **CE1** | **REPORT_SPRINKLER_NETWORK, the positive** - the wet system by its name | `elementCount` equals the System Browser's count for the system plus its base equipment; one pipe's Inside Diameter and Length in Properties equal its `inner_diameter_m` and `length_m`; every sprinkler has a connector joined to a pipe or a fitting. Then `heron_sprinkler_takeoff.qa()` on the JSON: no FAIL but the K-factors **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #1004) - RE-RUN ON THE CARD'S CURRENT VERSION.** The card is now PROVEN at version 3 (see the top of this group): the read of *Fire Protection Wet 1* ran on Revit 2020. Not run: the comparison with the System Browser's count, one pipe's Inside Diameter and Length in Properties, and `heron_sprinkler_takeoff.qa()`. |
| **CE2** | **The D-30 negative** - the domestic water system's name, then `*` with a pipe of the WET system selected | The name: system null, nothing read, a finding names it. The selection: not one domestic water element in the network **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #1004) - RE-RUN ON THE CARD'S CURRENT VERSION.** Version 3's negative is the unknown system name. Not run: this item's own cases - the domestic water system's name, and `*` with a pipe of the wet system selected. |
| **CE3** | **The K-factor read-back** - one sprinkler type's Properties open | `k.parameter` is the text the palette shows for its K-Factor; `k.connector` is a raw number. **Write down what unit `AssignedKCoefficient` is in** - Heron never converts it, and knowing it would let the page offer it **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #1004) - still owed.** Nothing recorded. |
| **CE4** | **A tap on a main** - a branch joined to the main with a tap (spud) fitting | The main has a connector of type `curve` at the tap; the brain splits the main there and its two parts add up to the main's length **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #1004) - still owed.** Nothing recorded. |
| **CE5** | **The fitting centre length** - read one elbow's location point and its two connector points | `at` is the elbow's insertion point; the length the brain adds to each pipe is the distance from it to that connector **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #1004) - still owed.** Nothing recorded. |
| **CE6** | **The whole flow in the Companion** - "run the hydraulics on this sprinkler system" in a chat | The Sprinkler panel opens with the system's 3D view; after the standard, the criteria, the K-factors and the fittings are answered and Suggest pressed, Calculate solves; the sheet writes HTML, CSV and, with Edge, a PDF **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #1004) - still owed.** The Companion's Sprinkler panel is not a card; nothing recorded. |
| **CE7** | **The solve against a listed hydraulic program** - the same remote area on the same model, calculated by a listed program | Demand and pressure at the source within 2 %. Until this row is done, the sheet says it is not a listed program, and that stays true after it **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #1004) - still owed.** Needs a listed hydraulic program. Nothing recorded. |
| **CE8** | **The Space outlines (phase 1b, docs/46 s13.2)** - the same model, its office Spaces placed | `spaces` lists each Space a head sits in once; one Space's `outline` drawn over the plan matches its boundary to the millimetre and `area_m2` its schedule Area; each head's `space_id` is its Space's. **Negative:** a head above a corridor with no Space has `space_id` null and is in no Space's list **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #1004) - RE-RUN ON THE CARD'S CURRENT VERSION.** The Space outlines belong to the read's spaces list; version 3's proof ran the read on P1102 MEP but not this item's office Spaces, the outline against the plan, or the head above a corridor with no Space. |
| **CE9** | **Spacing on a real layout** - one office whose heads were placed to a known spacing, its hazard class and limits given on the panel | Each head's S and L on the panel equal the spacing measured with Revit's Measure tool, within 10 mm; the branch angle read from the pipes is the plan's; a head moved 1 m too close to a wall turns that head FAIL and no other **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #1004) - still owed.** Nothing recorded. |
| **CE10** | **Fire water against a consultant's sheet** - the same remote area, with the project's standpipe and pump data | The total flow, the source pressure, the tank volume and the pump's pressure at the demand equal the consultant's figures, or the difference is explained (the source pressure is the highest single demand, not a combined solve - docs/46 s13.1) **Proof read 2026-12-03 (R4, a cloud session, no Revit; issue #1004) - still owed.** Needs a consultant's sheet. Nothing recorded. |

**Then sign** REPORT_SPRINKLER_NETWORK on CE1, CE2 and CE8. It also needs **one store row** on the owner's PC
before a chat can route to it there ([the put_fragment recipe](../../brain/heron_scope.py)).

**Written back 2026-11-12, read in a cloud container (no Revit) - nothing was run here.** Since this group was
written: `REPORT_SPRINKLER_NETWORK` reads PROVEN on its card, at version 1 - its `proof` block is signed by Ajmal PS,
2026-11-02, on P1102 MEP, Revit 2020, session 59096. So where this page calls a card named here DRAFT, or says nothing
has run in Revit, that was true when it was written and is out of date as a statement about the card. Whether CE1 to
CE10 were what that proof ran is NOT sorted here: for the owner.
**On 2026-11-21 the card went back to DRAFT, at version 2** (row [5b-1910](../fragment-issues/row-5b-1910.md)); it is PROVEN at version 3
again (signed 2026-11-26 - see the note under the heading). The run that version 2 owed is [Group PA](group-pa.md).

### Ready to run (2026-12-09)

Written by session J15 in a cloud session with no Revit. **Nothing here has run.** A scratch copy with one wet system (alarm valve as base equipment) and a domestic water system sharing no pipe.

- **CE1, CE2, CE8, Revit 2024 - job file.** Type the FILL IN values, then `python tools/batch-prove.py tools/jobs/j15-1004-release-2024-2026-12-09.yaml --release 2024 --only report-sprinkler-network --dry-run`, then with `--session <pid>`. The card is PROVEN at v3 on 2020, so this writes `report-sprinkler-network@2024`. **Then look:** `elementCount` = the System Browser's count + base equipment; one pipe's Inside Diameter and Length in Properties = its `inner_diameter_m` and `length_m`; CE8's spaces each once, one outline against the plan, a head over a corridor with no Space has `space_id` null. **Fail:** any of those differs.
- **CE2's second half - in a chat.** Select one pipe of the WET system. Type: *"Read the sprinkler network of the selected system."* **Pass:** not one domestic water element in the answer.
- **CE3 - a look in Revit.** Open one sprinkler type's Properties. Compare K-Factor with the run's `k.parameter`; write down the unit `k.connector` is in.
- **CE4, CE5 - read the JSON beside the model.** CE4: a branch on a tap - the main has a `curve` connector at the tap, its two parts add up to its length. CE5: one elbow - `at` is its insertion point.
- **CE6 - in a chat.** *"Run the hydraulics on this sprinkler system."* **Pass:** the Sprinkler panel opens with the 3D view; after the standard, criteria, K-factors and fittings, Suggest then Calculate solves; the sheet writes HTML, CSV and (with Edge) PDF.
- **CE7, CE9, CE10 - the owner's eyes.** CE7 needs a listed hydraulic program (within 2 %); CE9 Revit's Measure tool against the panel's S and L (within 10 mm), then move one head 1 m toward a wall - only that head FAILs; CE10 a consultant's sheet.

Prepared in a cloud session with no Revit (session J3); nothing below has been run. Issue #906.

Only CE8, which issue #906 owes for row 5b-338 (a head above its Space's top). `report-sprinkler-network` is
PROVEN v3 on **Revit 2020** (P1102 MEP), so no job file runs this; it is a read in the chat and a look. Model: a
saved scratch copy of **P1102 MEP, Revit 2020** - on the v3 proof its *Fire Protection Wet 1* heads sit at
6.25 m in Space *53 EDP II 53* (id 380510) on Level 2.

- **CE8 - arrange.** In the copy, select Space *53 EDP II 53* and lower its Limit Offset until the Space's top is
  **below 6.25 m** (the heads' height), so the heads are above the Space. Note the old value. Find one head of the
  system above a corridor with **no Space** under it - write its id (if none, write NOT COVERED for the negative).
- **CE8 - read.** Type in the chat: *"Which space is each sprinkler in on the Fire Protection Wet 1 system?"*
  The reply must name `REPORT_SPRINKLER_NETWORK`. Look at `spaces` and each head's `space_id`.
- **Pass:** the heads above the lowered Space still carry `space_id` 380510 and are listed once under it (the
  fix of row 5b-338); one Space's `outline` matches its boundary in the plan and `area_m2` its schedule Area; the
  corridor head has `space_id` null and is in no Space's list.
- **Fail:** the heads above the Space read `space_id` null or "in no space" - row 5b-338 is back; or the corridor
  head is put in a Space.
- Put the Limit Offset back with Ctrl+Z (or close the copy without saving).
