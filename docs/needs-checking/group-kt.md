# Needs checking — Group KT

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone. **The
> register's rules, and every group's place in it, are on that page.** A new row for this group goes in
> this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads it back
> into the register for every tool that reads it, so a row here is seen exactly as it was seen there.

## Group KT - spot coordinates in a view: `ADD_SPOT_COORDINATES` (2026-11-01)

**Tracked as GitHub issue [#984](https://github.com/Ajmalpshaik/Heron-AI/issues/984) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Reconciled 2026-12-03 (D2, a cloud session, no Revit; issue [#984](https://github.com/Ajmalpshaik/Heron-AI/issues/984)).** Each owed item was read against the proof block on its card as `main` holds it, and against every other recorded run of that card in the register. Nothing was run again and nothing was signed. An item is struck only where a recorded run on a named model ran its own case, positive and negative, on the release it asks. `ADD_SPOT_COORDINATES` is version 1 and PROVEN (signed 2026-11-13, *P1102 MEP*, Revit 2020, session 41776, rolled back): 10 spot coordinates placed on ducts, which also **records that the spots gave back no text through the API**, and a negative with an unknown type name that placed none. That is a Revit 2020 pair on a different model with a different negative from KT3's, so KT3 is left owed with the match written on it - the owner can take it as his. **Still owed: KT0 to KT5. Struck: none. Re-run on a new version: none.**

Asked for in the modeller's words: *"add spot coordinates to these column corners"*, *"put a spot
coordinate on this point"*, *"show the north/east coordinates of these grid intersections"* - Revit's
Annotate > Spot Coordinate. Nothing in Heron placed one: `REPORT_SPOT_DIMENSIONS` reads them,
`ADD_SPOT_ELEVATIONS` places heights, not north and east. `brain/heron_retrieve.py`, Revit 2024, offered
`REPORT_SPOT_DIMENSIONS`, `ACQUIRE_COORDINATES` and `REPORT_LOCATION` for the three.

| What | Where | What it does |
|---|---|---|
| `ADD_SPOT_COORDINATES` (MODIFY) | [`brain/fragments/add-spot-coordinates`](../../brain/fragments/add-spot-coordinates/fragment.yaml) | Places a spot coordinate on each element handed in, in **one view**, of the spot coordinate type the modeller **names** - at the middle of the face that looks at the viewer, or with `at` "corners" at each end of its straight edges; with two or more **grids** selected, at each grid intersection, on the highest upward face of the other selected elements under it (plans only). **No type named, or one no spot coordinate type has: nothing is placed** and the loaded types are listed. Views Revit cannot annotate - a schedule, a sheet, a legend, a drafting view, a perspective, an unlocked 3D view, a template - are refused by name. Named and left: no face looking at the viewer, a spot already within 1 mm of the point, refused by Revit, of another model. Every spot read back - its type, its view and the text Revit shows - and a wrong one removed inside the same undo |

**What is done and what is not.** It compiles on all eight releases (`tools/check-fragments-compile.py`,
2026-11-01, a Linux container). Every Revit member it uses was looked up with `tools/api-surface
--members` for 2020 to 2027 and is present with the same signature in all eight -
`NewSpotCoordinate(View, Reference, XYZ, XYZ, XYZ, XYZ, bool)` among them. **Nothing here has run in
Revit.** The card is DRAFT.

**Not known from the assemblies, and recorded here rather than guessed** (KT2 to KT5 measure them): which
spot coordinate types the metric architectural template has; **whether `Dimension.ValueString` gives back
a spot coordinate's north and east at all** - the card says so when it gives back nothing; whether
`Dimension.Origin` of a spot is the point it marks (the card's no-stacking check relies on it); whether
Revit accepts a column's TOP face as the reference in a plan where the column is cut below its top
(`ADD_SPOT_ELEVATIONS`' proof saw many *"references are no longer valid"* on L3); and whether Revit
places a spot coordinate in an elevation, a section and a locked 3D view, all of which the card allows.

**Routing.** Measured through `heron_retrieve.find` on two scratch stores, before and after the card,
with and without the question flag: *"what are the coordinates of this point"* moved onto this write and
was declared on `REPORT_LOCATION` - [row 5b-1377](../fragment-issues/section-5b-rows-1376-1400.md), FIXED.
*"space these round a point"* moved from one write it does not name to another - row 5b-1378, OPEN.

**The model - a scratch project from the metric architectural template in Revit 2024.** Never a working
model. Every run below is rolled back except KT1's arrangement and KT5's one run. The job file is
[`tools/jobs/add-spot-coordinates-kt-2026-11-01.yaml`](../../tools/jobs/add-spot-coordinates-kt-2026-11-01.yaml)
(`--dry-run` reads it back and sends nothing). Every line below with `HERON_CLIENT_ID=heron-pc`,
`--session <process id>` when two Revits are connected, and `< /dev/null`.

| # | Run | Look for |
|---|---|---|
| **KT0** | *Open.* Revit 2024, a new project from the metric architectural template, **nothing selected**, Changes on at the ribbon | The title bar names the scratch project **Proof read 2026-12-03 (D2, a cloud session, no Revit; issue [#984](https://github.com/Ajmalpshaik/Heron-AI/issues/984)) - STILL OWED.** Open step on Revit 2024. Nothing records it. |
| **KT1** | *Arrange, and KEEP it.* By hand on Level 1: F1 (a rectangular 200 mm floor), C1 (a 400 x 400 mm concrete column standing on F1), grids A and B one way and 1 and 2 the other, all crossing over F1, and one text note T1 in "FloorPlan: Level 1". Save | "FloorPlan: Level 1" shows F1, C1, the four grids and T1, and no spot coordinate **Proof read 2026-12-03 (D2, a cloud session, no Revit; issue [#984](https://github.com/Ajmalpshaik/Heron-AI/issues/984)) - STILL OWED.** Arrangement step (F1, C1, four grids, T1). Nothing records it. |
| **KT2** | *Read the types - also the "none named" negative.* `add-spot-coordinates` with `--write`, `view` Level 1, `spotType` left out, F1 selected | `placed` 0, *No spot coordinate type was named, and one is never chosen for you*, `typesLoaded` listing the types. Write one into the job file, both legs **Proof read 2026-12-03 (D2, a cloud session, no Revit; issue [#984](https://github.com/Ajmalpshaik/Heron-AI/issues/984)) - STILL OWED.** **Part answered, with a different refusal.** The proof's negative named a spot type that does not exist (*No spot coordinate type is called 'Zz No Such Spot' ... Nothing was placed.*, `typesLoaded` listed). This item's is the type LEFT OUT (*No spot coordinate type was named, and one is never chosen for you*), which never ran. |
| **KT3** | *The D-30 positive, and its negative - THE NEGATIVE FIRST.* The job file | Negative: the text note - `placed` 0, T1 in `notPlaced`. Positive: `placed` 1 on F1, `newSpots` 1 id, `report` quoting the text the spot shows - **record** whether it gave back text at all **Proof read 2026-12-03 (D2, a cloud session, no Revit; issue [#984](https://github.com/Ajmalpshaik/Heron-AI/issues/984)) - STILL OWED.** **Part answered, not enough to strike.** `add-spot-coordinates` is PROVEN at version 1 (signed 2026-11-13, *P1102 MEP*, Revit 2020, session 41776, rolled back). Positive: `placed` 10 on ducts in a callout, and it **records that the spots gave back no text through the API** - this item's *record whether it gave back text at all*. Negative: an unknown type name, `placed` 0. Not run: this item's negative (the text note T1 in `notPlaced`), the one floor F1, and Revit 2024. The owner may take the proof's pair as this item's; that is his call. |
| **KT4** | *Corners, grids and the refusals.* C1 alone with `at` corners; the four grids with F1; F1 with `view` an unlocked 3D view, then a schedule; F1 with `spotType` a spot elevation type; F1 in a section and an elevation of Level 1 | C1: `placed` 4 - **record** whether Revit took the column's top face in a plan that cuts it. Grids: `placed` 4, *grid A/1* and its like. 3D and schedule refused by name. Spot elevation type refused as one. Section and elevation: **record** whether Revit placed it or refused **Proof read 2026-12-03 (D2, a cloud session, no Revit; issue [#984](https://github.com/Ajmalpshaik/Heron-AI/issues/984)) - STILL OWED.** No recorded run of corners, grid intersections, a 3D view or schedule, a spot elevation type, a section or an elevation. The proof placed spots at the middle of faces of ducts only, so whether Revit takes a column's top face is still unrecorded. |
| **KT5** | *Kept, through `try-once`, on the modeller's yes.* KT3's positive on the saved project, "Level 1" in front | Keep or Discard. Then the same run again places nothing - *a spot coordinate is already there* - and REPORT_SPOT_DIMENSIONS on Level 1 lists the spot with the same text: the second route **Proof read 2026-12-03 (D2, a cloud session, no Revit; issue [#984](https://github.com/Ajmalpshaik/Heron-AI/issues/984)) - STILL OWED.** The kept run: nothing recorded. The proof is rolled back. |

### Ready to run (2026-12-09)

*Written by J8 in a cloud session with no Revit - nothing here has been run.* `tools/jobs/add-spot-coordinates-kt-2026-11-01.yaml` is NOT used: its setup step `select-by-category-name` is retired and batch-prove refuses it. Revit 2024; Changes ON; Ask to Keep OFF except KT5.

**KT0 and KT1 - by hand.** A new project from the metric **architectural** template; on Level 1: F1, C1, grids A, B, 1, 2 over F1, one text note T1, as KT1 says. Save. **Pass:** the plan shows them and no spot coordinate.

**KT2 - by hand, rolled back.** Select F1 only, then:

```bash
python mcp/client/heron_bridge_client.py validate --session <pid> --write --set "view=Level 1" --negative-set "view=Level 1" --negative-set "spotType=Zz No Such Spot" --out "%TEMP%/heron-work/j8/kt2.json" add-spot-coordinates < /dev/null
```

**Pass:** positive `placed` 0, *No spot coordinate type was named, and one is never chosen for you*, `typesLoaded` lists the types. **Write one type name into both `spotType` lines** of `tools/jobs/j8-kt-spot-coordinates-revit2024-2026-12-09.yaml` (they read FILL IN, so the dry run refuses until then). **Fail:** anything placed.

**KT3 - a batch:**

```bash
python tools/batch-prove.py tools/jobs/j8-kt-spot-coordinates-revit2024-2026-12-09.yaml --release 2024 --dry-run
python tools/batch-prove.py tools/jobs/j8-kt-spot-coordinates-revit2024-2026-12-09.yaml --release 2024 --session <pid>
```

**Pass:** positive `placed` 1 on F1, `newSpots` 1 id, `report` quoting the spot's text - write down whether Revit gave any text; negative `placed` 0, T1 in `notPlaced`. **Fail:** binding note not 1 element, or a spot left on the plan.

**KT4 - by hand, each rolled back** (the same `validate` line as KT2 with `--set "spotType=<KT2's type>"` in both legs and the negative `--negative-set "spotType=Zz No Such Spot"`): select C1 and add `--set at=corners`; select the four grids and F1; select F1 with `view` an unlocked `{3D}`, then a schedule; F1 with `spotType` a spot ELEVATION type; F1 with `view` a section, then an elevation. **Pass:** C1 4 (write down whether Revit took the top face in the cut plan); grids 4 named *grid A/1* and the like; 3D and schedule refused by name; spot elevation type refused; section and elevation - write down placed or refused.

**KT5 - kept, on the owner's yes** (PROVEN, so the chat, not `try-once`). Ask to Keep ON, Level 1 in front, select F1 and type:

> add a spot coordinate of type <KT2's type> to this floor in Level 1

Press **Keep**. Then the same sentence again, then: *"list the spot dimensions in Level 1"*. **Pass:** one spot kept; the second run places nothing - *a spot coordinate is already there*; the list shows that spot with the same text. **Fail:** a second spot stacked on the first.
