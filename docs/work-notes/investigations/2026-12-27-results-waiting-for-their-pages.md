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
  lost. Repaired since: version 3 (row 5b-2576).
- `PLACE_FABRIC_SHEET` v1: no type and a duct refused, a sheet placed on a slab. **FAIL:** a point far
  outside the slab read KEPT with 3 modified - passed to another session, which holds the repair.

### Runs that passed, 2026-12-28, thirteenth batch

Revit 2024, scratch models and copies of Revit's own samples. A run is not a proof: nothing is signed
and no status changes. A version is the card's at the commit of the run; where the run did not name
one, it is the card's at `869639d19` and at `71d1ffeda`. What was found wrong in the same batch is
not here.

| Tool and version | What was run | What must refuse, and did |
|---|---|---|
| `CREATE_MEP_PLACEHOLDER` v1, `CONVERT_MEP_PLACEHOLDERS` v1, `SET_MEP_SYSTEM_TYPE` v1 | two placeholder pipes made and converted; a hot water system set and read back | a real pipe and a pipe asked onto Supply Air left alone |
| `CONVERT_TO_FLEX_DUCT` v2 | refusals only; no good case run | open ends, a pipe, the maximum length, a type that is not there |
| `PROPOSE_MEP_OPENINGS` v6 | 400 x 300 for 300 x 200 with 50; 161 for a 50 pipe (outside 60.3) with 50 | a duct that stops short proposes none |
| `ADD_SPOT_ELEVATIONS` v1, `ADD_SPOT_COORDINATES` v1, `DIMENSION_ELEMENT_FACES` v2 | top, underside and wall top; 4 corners; 5 walls of 200 | no spot type named |
| `CREATE_SCHEDULE` v4, `ADD_SCHEDULE_FIELDS` v3, `SET_SCHEDULE_FIELD_ORDER` v1, `GROUP_SCHEDULE_HEADERS` v1, `SET_SCHEDULE_APPEARANCE` v5, `READ_SCHEDULE_CONTENTS` v1 | made, plain and combined fields, ordered, headers grouped, heading set, read | an unknown field named; an unknown one in an order moves nothing; a taken name gives another, said |
| `CREATE_FILL_PATTERN` v1, `CREATE_LINE_STYLE` v4, `SET_TEXT_TYPE` v1, `REPORT_MIRRORED_INSTANCES` v1 | a pattern, a line style, a text type copied, a report | the same name again, 0 spacing, a bad colour |
| `CREATE_STAIRS` v4, `CREATE_SHAPED_STAIRS` v2, `CREATE_GRIDS` v5, `SET_DATUM_BUBBLES` v1 | a straight stair, a U and a spiral, 3 grid lines | too tight a stair, a taken grid name, bubbles in 3D, a bad word |
| `CREATE_ANGULAR_DIMENSION` v2, `SET_DIMENSION_TYPE` v1, `CREATE_3D_VIEW` v1, `OVERRIDE_GRAPHICS_IN_VIEW` v2, `READ_GRAPHIC_OVERRIDES` v2, `RESET_GRAPHIC_OVERRIDES` v2, `SET_CATEGORY_GRAPHICS` v3, `COLOR_BY_PARAMETER` v2 | 90 degrees between walls and between grids; a type copied and changed; a 3D view; overrides set, read and reset; colour by Length, 2 groups | a colour given by name, and it says how (255,0,0) |
| `CREATE_PLAN_VIEW` v3, `TAG_ELEMENTS_IN_VIEW` v10, `OFFSET_TAGS_FROM_HOST` v2, `STACK_TAGS` v2, `CREATE_LINEAR_DIMENSION` v5 | a plan, tags with leaders, offset, stacked; 6200 between two walls | tags in a plan whose crop leaves the walls out |
| `CREATE_SHEETS` v8, `PLACE_VIEW_ON_SHEET` v6, `CENTER_VIEWPORTS_ON_SHEETS` v2, `CREATE_REVISION` v1 | two sheets, a view placed and centred (a view bigger than the title block is named), a revision | - |
| `SET_SHEET_REVISIONS` v2, `COMPARE_VIEW_TEMPLATES` v1 | attached and taken off; two templates compared | the same again reads NOTHING CHANGED |
| `EDIT_MEP_SIZES` v1 | add 2, remove | adding again and removing one not there change nothing |
| `TRANSFER_PROJECT_STANDARDS` v1 | 2 copied, again 0 | overwrite with all |
| `CREATE_VIEW_FILTER` v6, `TEST_VIEW_FILTER_MATCH` v1, `APPLY_VIEW_FILTER` v5, `COPY_VIEW_FILTERS` v3, `REMOVE_VIEW_FILTER` v2 | contains 200 catches 135 walls; applied, copied, copied again, removed | - |
| `CREATE_SIMILAR` v1, `MIRROR_ELEMENTS` v3 or v4, `CREATE_TEXT_NOTE` v3 | at a point, mirrored, a note | two mirror points the same read NOTHING CHANGED, repaired since in `MIRROR_ELEMENTS` version 4 |
| `CREATE_OPENING` v7, `RENUMBER_SEQUENTIAL` v4 or v5, `CREATE_ASSEMBLY` v2, `CREATE_PARTS` v1, `SPLIT_MEP_RUN` v3, `CREATE_RAILING` v1 | a wall opening, W-07 to 09, an assembly, parts, a split, a railing path | an opening off the end of the wall; a split beyond the end |
| `PLACE_FAMILY_INSTANCES` v10 or v11, `CREATE_FOUNDATION_SLAB` v1, `CREATE_WALL_FOUNDATION` v1, `PLACE_COLUMN_REBAR` v1, `PLACE_FOOTING_REBAR` v1, `CHECK_REBAR_AGAINST_SPEC` v1 | columns and a footing, a slab, a wall foundation, 4 bars in a column, footing bars, the check | a crossed boundary; a wall foundation again |
| `CREATE_TRUSS` v1, `CREATE_BEAM_SYSTEM` v2 | both made | an open beam system boundary |
| `ISOLATE_ELEMENTS` v1, `SHOW_ELEMENTS` v1, `SET_PROJECT_INFORMATION` v2, `CREATE_PHASE_FILTER` v1, `SET_VIEWPORT_TITLE_LINE` v1, `SET_REBAR_COVER` v1 | isolated, shown, project information set, a phase filter, a title line | a wrong information name; a rebar cover refusal |
| `CREATE_LINE_PATTERN` v1, `SET_MATERIAL_PROPERTIES` v5, `CREATE_REBAR_COVER_TYPE` v1, `SET_REBAR_COVER` v1, `CREATE_LOAD_CASE` v2, `CREATE_LOAD_COMBINATION` v1 | all made or set | each had a refusal case that refused |
| `SET_GRAPHIC_DISPLAY_OPTIONS` v3, `SET_REVISION_SETTINGS` v1, `REORDER_REVISION` v1, `SET_SUN_SETTINGS` v2 | set and reordered | the date 21-06-2026 refused in words |
| `CREATE_ANALYTICAL_ELEMENTS` v1, `SET_VIEW_WORK_PLANE` v1, `PLACE_BOUNDARY_CONDITIONS` v1, `PLACE_STRUCTURAL_CONNECTIONS` v1 | an analytical member, a work plane, the connection types listed, a connection made | boundary conditions on Revit 2023 to 2026, in words |
| `CREATE_GLOBAL_PARAMETER` v1, `SET_PARTS_EXCLUDED` v1, `SET_LINK_ROOM_BOUNDING` v3, `SET_DATUM_EXTENT_TYPE` v2, `DIVIDE_PARTS` v4 | all set; `DIVIDE_PARTS` says why it made none | - |
| `SELECT_UNENCLOSED_ROOMS` v3, `CHECK_LINK_COORDINATES` v2, `CHECK_STRUCTURAL_SUPPORTS` v2, `FIND_DEGENERATE_LINES` v2, `REPORT_AREAS` v1, `REPORT_COLOR_FILL_SCHEME` v1, `REPORT_RENDER_SETTINGS` v2, `REPORT_VISUAL_PRESET` v4, `SELECT_DIMENSIONS_BY_VALUE` v1, `SELECT_SCOPE_BOXES` v2, `CHECK_CATEGORY_MISMATCH` v2, `REPORT_ADDIN_DATA` v1 | reads only | - |
| `SET_VIEW_FILTER_CATEGORIES` v3, `COPY_ELEMENTS_BETWEEN_DOCUMENTS` v4 | categories set; the copy was refusals only here | the copy refused in words, outcome NOTHING CHANGED |
| `PLACE_AREA_REINFORCEMENT` v1, `MANAGE_SHEET_SETS` v5, `MANAGE_EXPORT_SETUPS` v1, `CREATE_VIEW_TEMPLATE_FROM_VIEW` v1 | reinforcement on a structural slab, a sheet set made and deleted, a setup, a template | - |
| `SET_MATERIAL_APPEARANCE` v4, `MERGE_REVISION` v1, `DELETE_REVISION` v2, `CREATE_REVISIONS_FROM_SHEET_DATES` v1, `EDIT_REBAR_NUMBERING` v1 | set, merged, deleted, numbering compacted | merge and delete with the wrong yes; revisions from sheet dates refused |
| `SET_MULLION_JOIN` v1, `TAG_VIEWS_BY_RULES` v1, `CREATE_TOPOSOLID` v2, `REPORT_CURTAIN_ELEMENTS` v3 | a continuous join; 3 view tags placed, a second run 0 with 7 already tagged; a toposolid; a report | - |
| `CREATE_REBAR_HOOK_TYPE` v1, `SET_VIEW_TEMPLATE_CONTROL` v2, `SET_CIRCUIT_NAMING_SCHEME` v3, `RELOAD_IMAGES` v1 | a hook type, template settings by their real names, a naming scheme made | an image name that is not there |
| `CREATE_KEY_SCHEDULE` v1, `ADD_KEY_SCHEDULE_ROWS` v1 | a key schedule and rows | a key already there left alone and said |
| `PLACE_BEAM_REBAR` v1, `PLACE_LINE_BASED_FAMILY` v3, `CREATE_MASS_FLOORS` v1 | beam bars, a concrete beam, mass floors | a second bar run refuses to double |
| `REMOVE_MASS_FLOORS` v1, `PLACE_REBAR_COUPLERS` v1, `PLACE_MULTI_REBAR_ANNOTATION` v1 | mass floors removed; the two others refusals only | no coupler family; no annotation type named |
| `SET_MASS_FLOOR_USAGE` v1, `CREATE_WALLS_BY_FACE` v1, `PLACE_REBAR` v1 | usage set, walls on a mass (first run), a straight bar | - |
| `CREATE_CURTAIN_SYSTEM` v2, `CREATE_REVISION_NUMBERING_SEQUENCE` v1 | both made | a second curtain system names the first; the same sequence name |
| `ADD_WIRE_TYPE` v1, `ADD_REVISION_CLOUD` v1, `EDIT_REVISION_CLOUDS` v1 | a wire type, a cloud in a plan, clouds reassigned | a missing insulation, naming the ones there; delete without yes |
| `CUT_GEOMETRY` v1 | cut and uncut, 5 of 5 | cut again, itself, an unclear word |
| `ADD_FAMILY_MODEL_TEXT` v4, `ADD_FAMILY_FLIP_CONTROL` v1, `SET_FAMILY_PREVIEW_VIEW` v1, `ADD_FAMILY_PARAMETERS` v5, `EXTRUDE_POLYGON_BETWEEN_PLANES` v1 | model text read back where asked, a flip control, the preview view, parameters | a wrong plane, naming the planes; a 0 mm value; 5 sides |
| `CREATE_REFERENCE_PLANES` v2, `EXTRUDE_POLYGON_BETWEEN_PLANES` v1, `CREATE_FAMILY_REFERENCE_LINE` v1, `FLEX_FAMILY` v9 or v10 | planes, a hexagon, a reference line, flexed 40, 60, 20 and it follows | - |
| `PLACE_DETAIL_COMPONENTS` v2, `COPY_ELEMENTS_BETWEEN_DOCUMENTS` v4, `LOAD_KEYNOTE_FILE` v2 | a dry run of 510 air terminals read back; a CRLF keynote file, 3 entries | a 3D view; a missing file |
| `ASSIGN_SCOPE_BOX_TO_VIEW` v2, `MOVE_VIEW_CUT_PLANE` v1, `REPORT_VIEW_CUT_PLANES` v1 | taken on and off; a view cut plane moved and read | an unknown scope box, naming the ones there |
| `CONNECT_AIR_TERMINALS` v6, `SET_DUCT_LINING` v1 | a terminal seated on the bottom of an oval duct, KEPT; lining with the type named | a duct 875 mm under the terminal (it would move it); two lining types and none named |
| `CHECK_SHEET_SETS_BY_PARAMETER` v2, `FILTER_ELEMENTS_BY_TYPE` v3, `REPORT_DATUM_EXTENTS` v1, `SELECT_BY_DESIGN_OPTION` v1, `REPORT_ROOF_REACH` v2 | reads: 25 carriers and no set; 155 in {3D}, 0 in a view that shows none; datums not shown; no design option | an unknown parameter; the roof report refuses in words |
| `IMPORT_CAD` v1, `LIST_CAD_LAYER_NAMES` v3, `DRAW_MEP_FROM_CAD` v1, `CONVERT_CAD_TO_DIRECTSHAPE` v2, `DELETE_REVISION_NUMBERING_SEQUENCE` v1, `ADD_ELECTRICAL_ANALYTICAL_NODE` v1 | a made-up DXF: two 400 x 300 ducts and an elbow on the lines, two 100 pipes with the corner named as not fitted; 2D linework makes no shape and says why; a sequence deleted; a bus and a source connected | a `.dxf` name; a wrong confirm and a second delete; a bus feeding a source |
| `SET_PANEL_SCHEDULE_TEMPLATE` v1, `EDIT_MEP_SYSTEM` v2, `COPY_TAGS_TO_REPLACEMENTS` v1 | a template made; a diffuser added and removed; a tag copied to a new desk | no source; an unknown panel; already on or not on the system; an unknown system |
| `PLACE_ADAPTIVE_POINTS` v2, `SET_ADAPTIVE_POINT_ORIENTATION` v1, `DRAW_FAMILY_POINT_CURVES` v1, `CREATE_CONCEPTUAL_FORM` v3, `DIVIDE_FAMILY_SURFACE` v3, `SET_DIVIDED_SURFACE_LAYOUT` v2, `REPORT_DIVIDED_SURFACES` v4 | an adaptive family: 4 points, curves, a 3000 x 3000 x 500 form, a divided face, its layout, the report | a taken place; a wrong word; a missing point; an unknown setting |
| `SET_FAMILY_LIGHT_SOURCE` v2 | a lighting fixture: a circle with a spot, lumens and kelvin, read back | no types; a rectangle for one type of two; 99000 K; a missing IES file; a wattage rolled back |

### Runs that passed, 2026-12-28, fourteenth batch

Revit 2024, as above. A version is the card's at `60ce409fc` and on main when this was written. A run is
not a proof.

| Tool and version | What was run | What must refuse, and did |
|---|---|---|
| `REPORT_ROOF_REACH` v2, `REPORT_GLOBAL_PARAMETERS` v3, `CHECK_ROOM_MEP_COMPLETENESS` v3, `FIND_LIBRARY_FAMILIES` v2, `LIST_GRIDS` v5 | reads: two roofs that overlap meet; a room no rule names is said and not passed; 3,062 library files; grids with their crossings | a folder that is not there is named |
| `CREATE_SHEETS` v8 | two sheets asked, the one with a good name made | the one with a colon in its name refused |
| `DELETE_ELEMENTS` v10, `CREATE_WALL_FOUNDATION` v1 | 3 walls deleted, counted by Revit; a wall foundation made | - |
| `SET_SCHEDULE_FILTERS` v4 or v5 | a number filter KEPT; the same again NOTHING CHANGED | text given for a number |

### Runs that passed, 2026-12-28, seventeenth batch

Revit 2024, scratch models with known answers, main `565944f86`. A version is the card's there. A run is not a proof. Faults seen in the same work went to the sessions repairing them, or have rows of their own (5b-3070 to 5b-3073, and those the next repair session writes).

| Job | What was run and came out right |
|---|---|
| A whole sheet | `CREATE_PLAN_VIEW` v4, `SET_VIEW_CROP` v5, `SET_VIEW_PROPERTIES` v5, `TAG_ELEMENTS_IN_VIEW` v11, `FIND_OVERLAPPING_TAGS` v2, `CREATE_DIMENSION` v6, `DIMENSION_ELEMENT_FACES` v3, `CREATE_SHEETS` v9, `PLACE_VIEW_ON_SHEET` v6, `SET_SHEET_TITLE_BLOCK` v3, `CENTER_VIEWPORTS_ON_SHEETS` v2, `LIST_VIEWS_ON_SHEET` v3, `EXPORT_SHEETS_TO_PDF` v3 (the PDF looked at) |
| A second storey | `COPY_ELEMENTS` v7 to a level, `CREATE_SECTION_VIEW` v2, `MEASURE_RUN_QUANTITIES` v2, `RENUMBER_SEQUENTIAL` v5, `TEST_VIEW_FILTER_MATCH` v1 |
| A small building | 5 walls, rooms of 23.04 and 13.44 m2, doors and windows, a floor of 42.64 m2, two ceilings at 2700, 4 room elevations, a 20 degree gable roof, walls shaped to it |
| Structure | grids, 6 columns of 0.486 m3 and 6 footings, 7 beams of 1.026 and 0.819 m3 by hand, supports 13 and 0, beam tags and spot heights, a schedule with totals |
| Electrical | 4 lights and a panel, a circuit of 4 x 96 = 384 VA, panel circuits, 3 wires, a panel schedule, a light taken off and added again |
| Drainage | a slope of 1.00 % (90 mm over 9 m), 3 drains connected, fixture connectivity 3 then 0, 3 elbows |
| Sheets and revisions | sheets made, copied and refused on a clash, viewports centred, a revision, its cloud and the sheets found by it |
| Clashes | 3 beams then none; duct weight 123.09 kg as by hand; `CHECK_MINIMUM_CLEARANCE` v7 |
| Spaces | spaces of 23.04 and 13.44 m2, 62.208 m3, actual supply 470 |
| Openings | a square crossing of a 102 pipe: 202 x 202 |
| Sprinklers | 8 heads at 4.0 x 3.0 m (12.00 m2 as by hand), coverage, risers and arms joined at the heads |
| VAV | drops, taps, elbows and diffuser joins; 1.667 m/s and the sizes at 2.5 m/s as by hand; the plan looked at |
| Pipe loop | 9 pipes, 7 elbows, 2 transitions, 2 joins to the boiler, no open end |
| Tray and conduit | elbows flat and rising, a tee of three ends |
| Areas, rooms, phases | an area of 104.16 m2 as by hand, room dimensions 8000, 8200 and 8400, 4 elevations, two phase settings and the selection by phase |
| Stair | a U stair, 20 risers of 180 with 280 treads, a slab opening of 1.04 m3 as by hand, tread numbers in the picture |
| Fire dampers | 3 crossings, rectangular and round dampers in the middle of the rated wall, joined |

Method walks on the same day, each on the head of a repair branch: system colours by view filter (3 filters, copied to a second plan, pictures looked at); parameters out to CSV and back (10 columns, read back right, Marks still 007); size breakdown; room set-up; views for each level; spaces and airflow.

### Checks whose page is not on this branch yet

| ID | Page | Result | Left |
|---|---|---|---|
| UV4 | Group UV | **PASS**, the second half, at `42e758711`: a length of 3000 with a wall of 3000.4 shown as 3000 says another value shows the same and is not exactly that number, and gives the two rules to use | move to the page once main is in |
| VQ19 | Group VQ | **PASS** at `0165345e6`, Revit 2024: `System Type` and `Base Constraint`, with a name nothing has, *greater than* and an ordinary filter beside it | move to the page once main is in |
| VQ20 | Group VQ | **Part** at `0165345e6`: the name nothing has ran on `Base Constraint` and passed. Which of the two sentences the reply says, and the refusal of *is above*, were not written down. VQ21 and VQ22 did not run: only Wires offer *Type* | those two points; move to the page once main is in |

### Runs that passed, 2026-12-28, fifteenth batch

Main, on a scene whose answers were known. A version is the card's on this branch. A run is not a proof.

| Tool and version | What was run | What must refuse, and did |
|---|---|---|
| `MEASURE_MEP_SLOPE` v1, `MEASURE_AVAILABLE_FALL` v2, `MEASURE_DISTANCE` v3, `MEASURE_RUN_QUANTITIES` v2, `FIND_DEAD_ENDS` v1, `CHECK_AIR_TERMINAL_SYSTEMS` v2 | a fall of 20 mm read as 1 in 100; a distance of 885.7; a run of 16000 mm; 4 dead ends; the air terminals' systems | - |

### Runs on the joined code, 2026-12-28, sixteenth batch

Revit 2024, a scratch model with known answers, at `c412130b1` (the same tree as main `565944f86`). A version is the card's there. A run is not a proof.

| Tool and version | What was run | What must refuse, and did |
|---|---|---|
| `MEASURE_CEILING_HEIGHT` v4 | a 2700 ceiling: 2700 mm, 100%; with a second one 2 x 2 m at 2400: 2400 mm, 14.4% (4 of 27.84 m2), the main one 2700 | a limit of 2438 under the 2700 ceiling: NO CEILING MEASURED, with the reason and what to raise |
| `CHECK_EQUIPMENT_CLEARANCE` v4 | a wall inside 2500 named | - |
| `FIT_MEP_JOINTS` v5, `PROPOSE_MEP_OPENINGS` v6, `CREATE_OPENING` v8, `AUDIT_MEP_OPENINGS` v3, `SET_MEP_INSULATION`, `SPLIT_MEP_RUN` | 1 elbow and 1 tap; 700 x 400, with 25 insulation 750 x 450; an opening in a wall; audit OK, and STALE after the wall moved 1000; insulation set; a split, undone | - |
| `SET_MEP_SLOPE` v2, `OFFSET_MEP_SECTION` v2 | 100 KEPT, 40 mm, 1.00%; 300 up at 45 degrees, five pieces | a slope of 0.01: REFUSED, *check the ratio* |
| `MEASURE_MEP_VELOCITY` v3 | 200 x 200 drops with 200 and 300 L/s: 5.0 and 7.5 m/s over a limit of 4, the same as Revit's own | - |
| `CONNECT_AIR_TERMINALS` v6, `FIT_MEP_JOINTS` v5 | with 200 x 200 drops, the 4 fittings made | Revit's own call seats the diffuser's face on the duct, so a neck needs a drop |
| `CREATE_SCHEDULE` v4, `SET_SCHEDULE_FILTERS` v6, `SET_SCHEDULE_SORT_GROUP` v4, `READ_SCHEDULE_CONTENTS` v1, `EXPORT_SCHEDULE_TO_CSV` v2 | *is greater than* 0 kept 14 ducts; the file read back has the same rows | *greater* REFUSED, with the list |

Seen in the same round:

- The reply of `MEASURE_CEILING_HEIGHT` v4 also lists every ceiling of the model twice, under inner names and in feet.
- `ASSIGN_LOCATION_DATA` v5 gives a storey 19 mm up. Being repaired (FIX24).
- With open duct ends in a system, Revit takes air in through each of them (a probe: 200 L/s became 73.8 and 126.2), so flow, velocity and sizes come out low and nothing says so. Being repaired (FIX26).

## Two things with no row to sit in

- **`PLACE_ROOMS`' refused point cannot be shown on Revit 2024:** Revit takes a far point, and a second
  room in one enclosed area.
- **No worksharing row can be run yet.** No scratch model here is workshared and Heron cannot turn it
  on. It needs one click by the owner on a scratch project.
- **`REPLACE_MATERIAL` version 7 on two shape-edited roofs** (`831bc8597`): the core and volume stayed the
  same, but neither roof had a Variable layer, so that case is NOT RUN. `CREATE_FLOOR` on a roof type
  refused `heightAboveLevel` by name, and made the roof without it.
