# Revit 2024 results waiting for their check pages - 2026-12-27

**Why they are here.** The TV and TW pages are being changed by open pull requests #2331 and #2336.
**Move each row into its page once those have merged, and keep the second half of this note until
somebody has read it.** Scratch projects and scratch copies of Revit's own samples. No proof: nothing is
signed or promoted.

| ID | Page | Result | Left |
|---|---|---|---|
| TW11 | [TW](../../needs-checking/group-tw.md) | **PASS**, on `831bc8597`: two marks to Section 2, one moved, the callout named with Revit's reason | - |
| TV3 | [TV](../../needs-checking/group-tv.md) | **Part, PASS.** 509 terminals, no mismatch | the negative - NOT RUN |
| TV4 | TV | **PASS.** `AUTO_SIZE_PIPE` v2: 13 single pipes needing 47 mm, with bores 40.8 and 51.4 listed, took 63 every time, also with the sizes in the other order (that one kept, Diameter read back 2 1/2"); sizes 15 and 20 refused, *needs 58.0 mm bore, which is larger than every size*. In the plumbing sample copy 2,219 of 3,056 pipes DO carry a flow, against what pull request #2331 records | - |
| TV5 | TV | **Part.** 266 rectangular and round unlined ducts agree. **FAIL** on lined ducts, being repaired in another session (row 5b-2520 on) | oval - NOT RUN; lined ducts on the repair |
| TV11 | TV | `PLACE_FLOW_ARROWS` on real ducts: run on the branch of pull request #2402, which holds the result | on main |
| TV12 | TV | **Part.** One group only | the rest of the row |

Also found that evening and already recorded by another session: a family export whose name matches
nothing gives no sentence ([issue #2377](https://github.com/Ajmalpshaik/Heron-AI/issues/2377), row 5b-2440).

## Group UM, seventh batch

Its page came in with pull request #2401, after this branch last took main. Branch of #2401 at
`aba5a4ff7`.

| ID | Result | Left |
|---|---|---|
| UM1 | **Part, PASS.** A pipe: 50 KEPT, 50 again NOTHING CHANGED. A cable tray: 310 and 320 KEPT and read back, with no word that they are not in the list - another session has that | the sizes in Cable Tray Settings, written down |
| UM3 | NOT RUN: both in one call | that |
| UM4 | **PASS.** `GROUP_ELEMENTS` does make a group, though the page says no tool does. The member alone: NOTHING CHANGED, in `blocked`; the member with a free desk: only the free desk moved | - |
| UM6 | **Part.** A wall as the CAD file: nothing made and `LIST_CAD_LAYER_NAMES` named, but the outcome reads NOTHING CHANGED, not REFUSED ([issue #2325](https://github.com/Ajmalpshaik/Heron-AI/issues/2325)) | the outcome word |
| UM11 | NOT RUN: a Variable layer, split regions and a sweep - no tool makes them, it needs a hand | all three |

## Group UL, eighth batch

Its page came in with pull request #2386, after this branch last took main. Run on 2026-12-28, main
`f8e4d65a5`. Its two findings are with the session that repairs UE54.

| ID | Result | Left |
|---|---|---|
| UL3 | **PASS**, the legends: sent twice, *Symbols* then *Symbols1*, *was here already*, 91 of 91 each | - (strike the row) |
| UL5 | **Run.** One new view with 2 of 2 lines; the mark stays behind, named only *1 x Views*; the other view does not come. **A line hidden with Hide in View does not come, and the reply does not say so** | the reply's words |
| UL6 | **PASS.** A closed file, 3 views twice, the new names, a comma refused with the sentence about `;`, the file unchanged and not open after. A name not found gives no list of the views the file has | - (strike the row) |

## Group UO, ninth batch

Its page came in with pull request #2402, after this branch last took main. Run on 2026-12-28, cards
as on main `f8e4d65a5`.

| ID | Result | Left |
|---|---|---|
| UO2 | **PASS.** Three ducts and one flex duct: *3 duct(s) weigh 1.07 kg in all. Fittings are not in it. NOT WEIGHED: 1 flex duct, which is not sheet metal.* It is also the flex-among-rigid case [row 5b-2340](../../fragment-issues/row-5b-2340.md) waits for, in part, on version 2 | - (strike the row) |
| UO12 | **PASS**, both halves: no `category BuiltInCategory` and no `curve Duct` line; one line at the end names them as not printed | - (strike the row) |

## Tenth batch, pages that are on main only

Main `da5dcaaa2`.

| ID | Result | Left |
|---|---|---|
| UO8 | **PASS**, complete: a room half over a floor is REFUSED, naming the floor and *covers 50% of it* | - (strike the row; [row 5b-2461](../../fragment-issues/row-5b-2461.md)) |
| UO7 | **PASS**, the owed section: 1,053 ducts handed on, 1 arrow, 1,051 in `notShown`, 1 with no direction and said | strike the row only if the page leaves nothing else; row 5b-2490 becomes FIXED |
| UN, `DUPLICATE_VIEWS` | **PASS**: `elements=selected` made 1 copy | - (row 5b-2465 may become FIXED) |
| UN, heat map | **Part, PASS.** Fine pipes: 6 painted, red in the picture; equal values say *all one colour*; Undo is said and *clear* works after it; a dry run of *clear* is refused (UN6); a template made from a clean view did not hold the style, and colours and legend show. The legend prints 4000.199995 | UN7: not caused |

## Group UR, eleventh batch

Main `e45a55ae7`, copies of Revit's own HVAC and plumbing samples.

| ID | Result | Left |
|---|---|---|
| UR1 | **PASS**, complete: in a plan without ducts, two types read *remaining 0* and 1053 ducts not shown | - |
| UR2 | **Part, PASS.** With HVAC Zones turned off the zone is not counted, and said | areas (the model had none) |
| UR10 | **PASS**, complete: a sheet with its title block copied and kept, and the reply says `any` was not used; a source without a title block refused; one used and one free: one made, the other in `notCreated` | - |
| UR11 | **PASS**, complete: pipes and a duct with a pipe type: 2 insulated, the duct left, types named; the other way round too; a duct alone refused | - |
| UR16 | **Part, PASS.** 126 valves in one call in 2.5 s; with `includeLinks=true`, 80 more blocked by the link, no linked ceiling over a valve | a host model with linked ceilings over valves |
| UR18 | **Part, PASS.** Tags in a dependent view and then none in its parent; spaces tagged on their own level; walls and ducts of two levels with what the view does not show named; a cropped plan that hides them all refused | walls or doors among other ducts; members of assemblies, beam systems and reinforcement |

## Runs with no check row of their own

All Revit 2024, 2026-12-27. The commit is not named for every one of these.

- **Reads on the HVAC sample copy** (`8c8218d57`): 83 reads with no input and 45 element reads on
  1,053 ducts and 509 air terminals; none threw.
- **The electrical sample copy** (`8c8218d57`): the same 83, and 45 on panels and conduits; none threw.
- **The plumbing sample copy** (`3d712269f`): the same 83, and 19 of the 45 on pipes; none threw.
- **As expected on the HVAC copy:** `SET_VIEW_SECTION_BOX`, `COLOR_BY_PARAMETER`,
  `RESET_GRAPHIC_OVERRIDES`, `SET_DUCT_LINING` (1,053 ducts in 29 s), `CREATE_VIEW_TEMPLATE_FROM_VIEW`,
  `SYNC_SPACES_WITH_LINKED_ROOMS`, `DRAW_MEP_SCHEMATIC`, `SPLIT_MEP_RUN`, `OFFSET_MEP_SECTION` (also
  lined), `AUTO_SIZE_MEP`, `COPY_ELEMENTS`, `CREATE_SCHEDULE`, `CREATE_VIEW_FILTER` per value,
  `CREATE_3D_VIEW`, `DUPLICATE_VIEWS` with detailing (73 tags came along), `CREATE_SHEETS` with no
  title block, `PLACE_VIEWS_ON_SHEET`, `EXPORT_VIEW_IMAGE` (the picture was looked at), the selections
  by phase, connector size, link and open ends, `FIND_OVERLAPPING_TAGS`, `DIAGNOSE_VISIBILITY`.
- **Refused with the reason:** `CREATE_PARALLEL_RUNS`, `CREATE_DIMENSION` on two ducts not parallel,
  `REMOVE_MEP_INSULATION` with none there, `LOAD_FAMILY` for an open unsaved family,
  `CONNECT_AIR_TERMINALS`, `COPY_FILLED_REGION_TYPE`, `PLACE_REINFORCEMENT_SYMBOLS`.
- `SAVE_DOCUMENT` of another open document, with closing: PASS.
- `FIND_NEAREST_ELEMENTS` and `CHECK_MINIMUM_CLEARANCE` with `against=selected`: PASS.
- `CONNECT_AIR_TERMINALS` v6, three diffusers and a duct: two taken back with the distance Revit would
  move them and *needs a drop*, one with no duct in range. PASS for the refusals; a good tap NOT RUN.
- `PLACE_ADAPTIVE_POINTS` v2: a point on the template's own refused, three placed: PASS.
- **Slow or long reads on the HVAC copy** (`831bc8597`): `REPORT_FAMILY_TABLES_IN_PROJECT` 31.2 s;
  `REPORT_SPACE_ENVELOPE` 807,915 characters and `REPORT_MODEL_GEOMETRY` 2,983,916, both passed to the
  session whose repair is pull request #2402.
- `LOAD_FAMILY` of an adaptive family was refused, with a guess that it comes from a newer Revit
  (`da5dcaaa2`).
- `CREATE_FLOOR` given a point of two numbers (`e45a55ae7`): the problem is said and nothing is
  made, but the outcome reads NOTHING CHANGED; to be repaired on `session/FIX8-20261228`
  ([issue #2325](https://github.com/Ajmalpshaik/Heron-AI/issues/2325)).
- `PLACE_FABRIC_SHEET` v1: no type and a duct refused, a sheet placed on a slab. **FAIL:** a point far
  outside the slab read KEPT with 3 modified - passed to another session, which holds the repair.

## Two things with no row to sit in

- **`PLACE_ROOMS`' refused point cannot be shown on Revit 2024:** Revit takes a far point, and a second
  room in one enclosed area.
- **No worksharing row can be run yet.** No scratch model here is workshared and Heron cannot turn it
  on. It needs one click by the owner on a scratch project.
- **`REPLACE_MATERIAL` version 7 on two shape-edited roofs** (`831bc8597`): the core and volume stayed the
  same, but neither roof had a Variable layer, so that case is NOT RUN. `CREATE_FLOOR` on a roof type
  refused `heightAboveLevel` by name, and made the roof without it.
