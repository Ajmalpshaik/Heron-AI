# Revit 2024 results waiting for their check pages - 2026-12-27

**Why they are here.** The TV and TW pages belong to another session, so their rows wait here.
**Move each into its page once that session is done with it, and keep the second half of this note
until somebody has read it.** Scratch projects and scratch copies of Revit's own samples. No proof: nothing is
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
- `EDIT_FLOOR_BOUNDARY` v2 (2026-12-28, `a633f7717`): Automatic Sketch Dimensions are named as
  lost. The session FIX8 has it.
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
