<!--
Heron-Agent:  none
Heron-Step:   18
Heron-Status: DRAFT
Heron-Since:  0.1.0
Heron-Layer:  brain
See docs/29-metadata-standard.md
-->

# 52 — Revit ribbon coverage: what Heron has, what is missing

> **Status: research, a picture of 2026-12-21.** The Heron column below was built again on that day from
> the live cards in `brain/fragments`. The first picture, of 2026-11-01 (WN-29, issue
> [#1007](https://github.com/Ajmalpshaik/Heron-AI/issues/1007)), had gone out of date: most of what it
> called missing has been built since. It is kept in this file's git history.
>
> **Nothing here is a build list, and nothing here is proven by being listed.** A card named below means
> a tool exists for that job. Whether it has been proven is the card's own `heron-status`, which no line
> here repeats. Ask `heron_lookup`, or search `brain/fragments`, before building anything a line below
> calls missing.

**How it was made.** The tools on Revit's own ribbon, 2020 to 2027, tab by tab, each beside the live card
that does the job. No Revit was run. What the API allows was read on 2026-11-01 from Autodesk's reference
pages, and the lines in **bold** on 2026-12-21 from the 2020-2027 reference assemblies - which say that a
call exists, not what it does in a real model.

**How to read a line.** *none* means no card does it. *Not possible* means the API has no way on any
release, unless a release is named. *No call found* means nobody has shown a way - a question still open,
not a no.

The general tools - select, count, move, copy, rotate, delete, set a parameter, change a type, hide - work
on every category and are not repeated on each line.

## What is missing and the API allows

Read off the tables below, in the order the library research of 2026-12-21 gave them. None is promised.

- A link shown by its own view, or custom, in a view of the host (2024 and later)
- HVAC zones on Revit 2027, through the call that replaced the old one
- Exports: gbXML, DGN, SAT, DWF, STL, OBJ, STEP
- Sheet collections (2025 and later)
- The preferred junction of a duct or pipe type, tap or tee
- A Navisworks coordination model as a link (2026 and later)
- Spares, spaces and slots in a panel schedule; a panel schedule on a sheet
- Fabrication: export to PCF, check the connections, load a configuration
- Which elements are monitored, and from which link; members added to or taken from an assembly
- Trim or extend one or many elements to a boundary
- Reference sections and callouts; Create Similar; free-form rebar; a new pipe fluid

## The API cannot do it (or needs another API)

- **Ramp** - no create method found in the reference (Autodesk has not said so in writing)
- **Model Text in a project, in-place family / mass, Roof by Face**
- **Spot Slope, Repeating Detail, first Legend Component, first Legend, Plan Region, Scope Box create, View Reference create, Phase create, Copy/Monitor, Scale, Split wall**
- **Switch Systems**
- **Steel plates, bolts, welds and cuts** - not the Revit API; the Advance Steel API through the Steel Connections add-in
- Radial and arc-length dimensions only from Revit 2025
- **In a family** (read 2026-11-11 from the reference assemblies 2020-2027, and on Revit 2020 and 2024):
  no visibility settings for a filled region, a detail line or a nested family, and no kinds of view on a
  symbolic line - `SET_FAMILY_FORM_VISIBILITY` refuses each by name; a nested Detail Items family is
  refused in a family's view on Revit 2020, so `PLACE_DETAIL_COMPONENTS` names the route that works
  (`PLACE_FAMILY_INSTANCES` on the level, then `LOCK_NESTED_FAMILY_TO_PLANES`)
- **Not inside a fragment's open change** (Heron's own limit, not the API's - every fragment runs inside one):
  Save As and Compact, which Revit refuses while a change is open; editing a floor's boundary in place,
  which needs sketch mode; Revit's graded region, which the API does not offer (a pad's excavation is the
  nearest). From the gap fill of 2026-10-12, retired 2026-12-04

## Still UNSURE - research before building

*Done 2026-12-03 (WN-68, issue [#1012](https://github.com/Ajmalpshaik/Heron-AI/issues/1012)): NO RESEARCH NOW, on the owner's word - a precast, steel or P&ID tool is built only when a real job asks for it.*

Precast split, CAM export and configurations · steel numbering, Connection Automation, steel cut
types · Generate Layout, fabrication multi-point routing, P&ID · Decal, Soffit, Floor by Face, Label
Contours, Link Topography · every line below that says *no call found*.

---

## Architecture, Massing & Site, Insert

### Architecture

| Ribbon tool | Heron | What is left, and what Revit's API allows |
|---|---|---|
| Wall: architectural, structural | `CREATE_WALL` | - |
| Wall by Face | `CREATE_WALLS_BY_FACE` | - |
| Wall: Sweep, Reveal | `PLACE_WALL_SWEEPS` | - |
| Door, Window | `PLACE_HOSTED_FAMILY` | - |
| Component: Place | `PLACE_FAMILY_INSTANCES`, `PLACE_HOSTED_FAMILY`, `PLACE_FAMILY_ON_FACE`, `PLACE_LINE_BASED_FAMILY`, `LOAD_FAMILY` | - |
| Component: Model In-Place | none | Not possible: the API makes no in-place family |
| Column: Architectural | `PLACE_FAMILY_INSTANCES` | - |
| Roof by Footprint | `CREATE_FLOOR`, `SLOPE_ROOF_EDGES` | The type decides: a roof type makes a flat roof, then its edges are sloped |
| Roof by Extrusion | `CREATE_EXTRUSION_ROOF` | - |
| Roof by Face | none | Not possible: no call makes one |
| Roof: Soffit | none | No call found |
| Roof: Fascia, Gutter; Floor: Slab Edge | `CREATE_EDGE_SWEEPS` | - |
| Ceiling: Automatic, Sketch | `CREATE_FROM_ROOM_BOUNDARIES`, `CREATE_FLOOR` | Revit 2022 and later. Not possible on 2020 and 2021 |
| Floor: Architectural, Structural | `CREATE_FLOOR`, `CREATE_FROM_ROOM_BOUNDARIES` | - |
| Floor by Face | `CREATE_MASS_FLOORS` | Makes the mass floors only. No call found for the floor itself |
| Curtain System | `CREATE_CURTAIN_SYSTEM` | - |
| Curtain Grid, Mullion | `ADD_CURTAIN_GRID_LINES`, `EDIT_CURTAIN_GRID_SEGMENTS`, `MOVE_CURTAIN_GRID_LINE`, `SET_CURTAIN_WALL_GRID`, `SET_MULLION_JOIN`, `SET_CURTAIN_PANEL_TYPE` | - |
| Railing | `CREATE_RAILING`, `EDIT_RAILING`, `SET_RAILING_TYPE` | - |
| Ramp | none | Not possible: no create call |
| Stair by Component, by Sketch | `CREATE_STAIRS`, `CREATE_SHAPED_STAIRS`, `ADD_STAIRS_LANDING` | No winder shape of its own |
| Model Text | `ADD_FAMILY_MODEL_TEXT` | In a family only. Not possible in a project: load a family that holds the text |
| Model Line | `DRAW_FAMILY_DETAIL_LINES` | The line kind asked for decides model or detail |
| Model Group | `GROUP_ELEMENTS`, `PLACE_MODEL_GROUPS`, `UNGROUP_ELEMENTS` | - |
| Room, Area | `PLACE_ROOMS`, `CREATE_AREA_PLAN` | - |
| Room Separator, Area Boundary | `CREATE_ROOM_SEPARATION_LINES` | - |
| Tag Room | `TAG_ELEMENTS_IN_VIEW`, `CENTER_ROOM_TAGS` | - |
| Tag Area | `TAG_AREAS` | - |
| Area and Volume Computations | `SET_AREA_VOLUME_COMPUTATIONS`, `REPORT_AREA_VOLUME_COMPUTATIONS` | - |
| Opening: By Face, Vertical, Wall | `CREATE_OPENING` | - |
| Opening: Shaft | `CREATE_SHAFT_OPENING` | - |
| Opening: Dormer | none | No call of its own. A vertical opening in the roof is the nearest |
| Datum: Level, Grid | `CREATE_LEVELS`, `CREATE_GRIDS` | - |
| Work Plane: Set, Show | `SET_VIEW_WORK_PLANE`, `REPORT_VIEW_WORK_PLANE` | - |
| Reference Plane | `CREATE_PROJECT_REFERENCE_PLANES`, `CREATE_REFERENCE_PLANES` | The second is for a family |

### Massing & Site

| Ribbon tool | Heron | What is left, and what Revit's API allows |
|---|---|---|
| In-Place Mass | none | Not possible: the API makes no in-place family. `CREATE_CONCEPTUAL_FORM` works in a mass family |
| Place Mass, Site and Parking Component | `PLACE_FAMILY_INSTANCES`, `LOAD_FAMILY` | - |
| Toposurface, Building Pad, Subregion (2020-2023) | `CREATE_TOPOSURFACE` | - |
| Toposolid (2024 and later) | `CREATE_TOPOSOLID`, `EDIT_TOPOSOLID`, `EDIT_SLAB_SHAPE` | - |
| Property Line | `CREATE_PROPERTY_LINE` | Revit 2027 only. Not possible on 2020-2026 |
| Merge Surfaces, Split Surface on 2020-2023, Label Contours | none | No call found |
| Graded Region | none | Not possible. A pad's excavation is the nearest |

### Insert

| Ribbon tool | Heron | What is left, and what Revit's API allows |
|---|---|---|
| Link Revit, Link CAD, Point Cloud | `LINK_FILES` | - |
| Link IFC | none | The modeller's own click, Insert > Link IFC; `LINK_FILES` names the file and says so |
| Coordination Model | none | **Possible from Revit 2026**: `ExternalData.CoordinationModelLinkUtils`. Not built |
| Link Topography, DWF Markup, Decal | none | No call found |
| Manage Links | `LIST_LINKED_MODELS`, `RELOAD_LINKS`, `SET_LINK_ROOM_BOUNDING`, `REPORT_EXTERNAL_REFERENCES`, `CHECK_LINK_COORDINATES` | - |
| Import CAD | `IMPORT_CAD`, `EXTRACT_CAD_CURVES`, `CONVERT_CAD_TO_DIRECTSHAPE`, `LIST_CAD_LAYER_NAMES` | - |
| Import gbXML | `IMPORT_GBXML` | - |
| Import PDF, Import Image | `IMPORT_IMAGE` | - |
| Manage Images | `LIST_IMAGES`, `RELOAD_IMAGES`, `FIND_PURGEABLE_ELEMENTS` | - |
| Load Family | `LOAD_FAMILY`, `FIND_LIBRARY_FAMILIES` | Folders on disk only, not Autodesk's cloud library |
| Insert from File | `INSERT_VIEWS_FROM_FILE`, `TRANSFER_VIEWS_BETWEEN_DOCUMENTS` | - |

## Structure, Steel, Precast, structural analysis

### Structure

| Ribbon tool | Heron | What is left, and what Revit's API allows |
|---|---|---|
| Beam, Brace, slanted Column | `PLACE_LINE_BASED_FAMILY` | - |
| Column, Isolated Foundation | `PLACE_FAMILY_INSTANCES` | - |
| Beam System, Truss | `CREATE_BEAM_SYSTEM`, `CREATE_TRUSS` | - |
| Connection | `PLACE_STRUCTURAL_CONNECTIONS`, `REPORT_STRUCTURAL_CONNECTIONS` | Connection Automation: no call found |
| Foundation: Wall, Slab | `CREATE_WALL_FOUNDATION`, `CREATE_FOUNDATION_SLAB` | - |
| Rebar | `PLACE_REBAR`, `PLACE_BEAM_REBAR`, `PLACE_COLUMN_REBAR`, `PLACE_FOOTING_REBAR`, `REPORT_HOST_REBAR`, `CHECK_REBAR_AGAINST_SPEC` | Free-form rebar is not built; `Rebar.CreateFreeForm` allows it |
| Area, Path, Fabric reinforcement | `PLACE_AREA_REINFORCEMENT`, `PLACE_PATH_REINFORCEMENT`, `PLACE_FABRIC_REINFORCEMENT`, `PLACE_FABRIC_SHEET` | - |
| Cover, and Cover Settings | `SET_REBAR_COVER`, `CREATE_REBAR_COVER_TYPE` | - |
| Rebar Coupler | `PLACE_REBAR_COUPLERS` | - |
| Rebar shape, bar and hook types | `CREATE_REBAR_SHAPE`, `CREATE_REBAR_BAR_TYPE`, `CREATE_REBAR_HOOK_TYPE`, `LIST_REBAR_TYPES` | - |
| Rebar numbering, view state | `EDIT_REBAR_NUMBERING`, `REPORT_REBAR_NUMBERING`, `SET_REBAR_VIEW_STATE` | - |
| Reinforcement Settings, Structural Settings | `SET_REINFORCEMENT_SETTINGS`, `SET_STRUCTURAL_SETTINGS`, `REPORT_STRUCTURAL_SETTINGS` | - |
| Span Direction | `SET_FLOOR_SPAN_DIRECTION`, `REPORT_FLOOR_SPAN_DIRECTION`, `PLACE_SPAN_DIRECTION_SYMBOLS` | The symbol from Revit 2025 |
| Beam justification, end extension, cutback | `SET_FRAMING_JUSTIFICATION`, `REPORT_FRAMING_JUSTIFICATION`, `SET_FRAMING_END_EXTENSION` | - |
| Attach column top or base | `ATTACH_COLUMNS` | - |
| Cope, end joins | `COPE_FRAMING`, `DISALLOW_JOIN` | - |
| Parts, Assembly | `CREATE_PARTS`, `DIVIDE_PARTS`, `MERGE_PARTS`, `CREATE_ASSEMBLY`, `CREATE_ASSEMBLY_VIEWS` | Adding to or taking from an assembly already made is not built; `AssemblyInstance.AddMemberIds` allows it |

### Steel and Precast

| Ribbon tool | Heron | What is left, and what Revit's API allows |
|---|---|---|
| Plate, Bolts, Anchors, Shear Studs, Welds, cuts | none | Not the Revit API: the Advance Steel API, through the Steel Connections add-in |
| Steel element numbering, holes | none | No call found |
| Precast: Split, Reinforcement, CAM Export, configurations | none | No call found. Shop drawings and production numbers have a Precast API, a separate DLL |

### Analyze, the structural half

| Ribbon tool | Heron | What is left, and what Revit's API allows |
|---|---|---|
| Loads, Load Cases, Load Combinations | `PLACE_STRUCTURAL_LOADS`, `CREATE_LOAD_CASE`, `CREATE_LOAD_COMBINATION`, `REPORT_STRUCTURAL_LOADS` | - |
| Boundary Conditions | `PLACE_BOUNDARY_CONDITIONS` | - |
| Analytical Member, Panel, Link: draw and adjust | `CREATE_ANALYTICAL_ELEMENTS`, `ADJUST_ANALYTICAL_ELEMENTS`, `ASSOCIATE_ANALYTICAL_ELEMENTS`, `REPORT_ANALYTICAL_MODEL` | Revit 2023 and later. The older analytical model of 2020-2022 has no reader |
| Check Supports | `CHECK_STRUCTURAL_SUPPORTS` | Heron's own geometric check, not Revit's analytical one |
| Analysis Results | `SHOW_ANALYSIS_HEATMAP` | Paints any number per element. Revit's stored results need the Results Builder, outside the core API |
| Analytical Automation, Consistency Checks | none | No call found |

## Systems and MEP analysis

### HVAC

| Ribbon tool | Heron | What is left, and what Revit's API allows |
|---|---|---|
| Duct, Flex Duct | `CREATE_MEP_RUNS` | - |
| Duct Placeholder | `CREATE_MEP_PLACEHOLDER`, `CONVERT_MEP_PLACEHOLDERS` | - |
| Duct Fitting | `FIT_MEP_JOINTS` | - |
| Duct Accessory | `PLACE_ACCESSORY_ON_RUN` | - |
| Convert to Flex Duct | `CONVERT_TO_FLEX_DUCT` | - |
| Air Terminal | `PLACE_FAMILY_INSTANCES`, `PLACE_FAMILY_ON_FACE`, `SET_AIR_TERMINAL_FLOW`, `CONNECT_AIR_TERMINALS` | - |
| Mechanical Equipment | `PLACE_FAMILY_INSTANCES`, `REPORT_CONNECTORS`, `CHECK_EQUIPMENT_CLEARANCE` | - |
| Mechanical Settings | `SET_MECHANICAL_SETTINGS`, `REPORT_MECHANICAL_SETTINGS`, `EDIT_MEP_SIZES`, `REPORT_DUCT_CONDUIT_SIZES` | - |
| Duct Sizing | `AUTO_SIZE_MEP`, `SET_MEP_SIZE` | By velocity only. No friction or static-regain method |
| Routing Preferences | `SET_ROUTING_PREFERENCE`, `REPORT_ROUTING_PREFERENCES`, `COPY_ROUTING_PREFERENCES` | Setting the preferred junction, tap or tee, is not built; `RoutingPreferenceManager.PreferredJunctionType` allows it |
| Justification | `SET_MEP_JUSTIFICATION`, `ALIGN_ELEMENTS` | - |
| Generate Layout | none | No call found |
| Duct System: create, add, remove | `CREATE_MEP_SYSTEM`, `EDIT_MEP_SYSTEM`, `CREATE_MEP_SYSTEM_TYPE`, `SET_MEP_SYSTEM_TYPE` | - |
| Insulation and Lining: add, edit, remove | `SET_MEP_INSULATION`, `REMOVE_MEP_INSULATION`, `SET_DUCT_LINING` | - |
| Change Slope, Disconnect | `SET_MEP_SLOPE`, `MEASURE_MEP_SLOPE`, `DISCONNECT_CONNECTORS` | - |
| Connect Into | `CONNECT_AIR_TERMINALS`, `CONNECT_OPEN_ENDS`, `FIT_MEP_JOINTS` | A route from equipment into a chosen main is drawn first; no one call does it |
| Trim / Extend | `TRIM_EXTEND_ELEMENTS` | Two straight elements to one corner, solved on plan |

### Fabrication

| Ribbon tool | Heron | What is left, and what Revit's API allows |
|---|---|---|
| Fabrication Part, Parts browser | `PLACE_FABRICATION_PART`, `REPORT_FABRICATION_SETUP` | - |
| Fabrication Settings: load a configuration or services | none | `REPORT_FABRICATION_SETUP` reads them. `FabricationConfiguration.SetConfiguration` and `LoadServices` allow the change |
| Design to Fabrication | `CONVERT_TO_FABRICATION` | - |
| Optimize Lengths, Change Service or Size, Hangers | `OPTIMIZE_FABRICATION_LENGTHS`, `CHANGE_FABRICATION_SERVICE_SIZE`, `ADD_FABRICATION_HANGERS` | - |
| Export to PCF, check the connections | none | `FabricationUtils.ExportToPCF` and `ValidateConnectivity` allow it on every release |
| Multi-point Routing | none | No call found |

### Plumbing and piping

| Ribbon tool | Heron | What is left, and what Revit's API allows |
|---|---|---|
| Pipe, Flex Pipe, Pipe Placeholder | `CREATE_MEP_RUNS`, `CREATE_MEP_PLACEHOLDER`, `CONVERT_MEP_PLACEHOLDERS` | - |
| Parallel Pipes | `CREATE_PARALLEL_RUNS` | - |
| Pipe Fitting, Pipe Accessory | `FIT_MEP_JOINTS`, `CAP_OPEN_PIPE_ENDS`, `PLACE_ACCESSORY_ON_RUN` | - |
| Plumbing Fixture, Sprinkler | `PLACE_FAMILY_INSTANCES`, `CONNECT_AIR_TERMINALS`, `CHECK_FIXTURE_CONNECTIVITY`, `REPORT_SPRINKLER_LAYOUT_SPACES`, `REPORT_SPRINKLER_NETWORK` | - |
| Segments and sizes | `CREATE_PIPE_SEGMENT`, `EDIT_MEP_SIZES`, `REPORT_PIPE_SEGMENTS`, `REPORT_PIPE_SCHEDULES` | - |
| Pipe Settings | `SET_MECHANICAL_SETTINGS` | A new fluid is not built; `FluidType.Create` allows it |
| Pipe Sizing | `AUTO_SIZE_PIPE` | By velocity only |
| Piping System, Slope, Insulation | `CREATE_MEP_SYSTEM`, `EDIT_MEP_SYSTEM`, `SET_MEP_SLOPE`, `SET_MEP_INSULATION`, `REMOVE_MEP_INSULATION` | - |

### Electrical

| Ribbon tool | Heron | What is left, and what Revit's API allows |
|---|---|---|
| Wire, Cable Tray, Conduit | `CREATE_WIRES`, `CREATE_MEP_RUNS` | - |
| Parallel Conduits | `CREATE_PARALLEL_RUNS` | - |
| Tray and conduit fittings | `FIT_MEP_JOINTS` | - |
| Equipment, Device, Lighting Fixture | `PLACE_FAMILY_INSTANCES`, `PLACE_FAMILY_ON_FACE`, `PLACE_HOSTED_FAMILY` | - |
| Voltages, Distribution Systems | `ADD_ELECTRICAL_DISTRIBUTION`, `REPORT_ELECTRICAL_SETTINGS` | - |
| Demand factors, Load classifications | `ADD_LOAD_CLASSIFICATION` | - |
| Wire types, conduit and tray sizes | `ADD_WIRE_TYPE`, `EDIT_MEP_SIZES` | - |
| Panel Schedules | `CREATE_PANEL_SCHEDULES`, `SET_PANEL_SCHEDULE_TEMPLATE` | Spares, spaces and moving a slot are not built; `PanelScheduleView.AddSpare` and `MoveSlotTo` allow it |
| Circuit: create, edit, select or disconnect the panel | `CREATE_MEP_SYSTEM`, `EDIT_MEP_SYSTEM`, `REPORT_PANEL_CIRCUITS`, `SELECT_BY_ELECTRICAL_CIRCUIT` | - |
| Circuit naming | `SET_CIRCUIT_NAMING_SCHEME` | Revit 2021 and later |
| Power distribution nodes, area-based loads | `ADD_ELECTRICAL_ANALYTICAL_NODE`, `ADD_AREA_BASED_LOAD` | Revit 2023 and later |
| Switch Systems | none | Not possible: no create call |

### Analyze, the MEP half

| Ribbon tool | Heron | What is left, and what Revit's API allows |
|---|---|---|
| Space, Space Separator, Space Tag | `PLACE_ROOMS`, `SYNC_SPACES_WITH_LINKED_ROOMS`, `CREATE_ROOM_SEPARATION_LINES`, `TAG_ELEMENTS_IN_VIEW` | - |
| Zone | `CREATE_HVAC_ZONE`, `REPORT_HVAC_ZONES` | Works to Revit 2026. **On 2027 the old call is gone and a new one is there** - `Analysis.GenericZone.CreateSpaceBased`, 2026 and 2027. The card does not use it yet |
| Heating and Cooling Loads | `READ_SPACE_LOADS`, `REPORT_SPACE_ENVELOPE`, `RUN_HEATING_COOLING_LOADS` | Revit's own run from 2027. Heron works out its own loads on every release ([44](44-building-loads-from-the-model.md)) |
| System Inspector, Pressure Loss | `REPORT_MEP_PRESSURE_DROP`, `REPORT_CONNECTOR_LOADS`, `MEASURE_MEP_VELOCITY` | - |
| Check Systems, Check Circuits, Show Disconnects | `TRACE_CONNECTIVITY`, `SELECT_BY_CONNECTION_STATUS`, `CHECK_FLOW_DIRECTION`, `REPORT_PANEL_CIRCUITS`, `READ_MODEL_WARNINGS` | - |
| Color Fill | `APPLY_COLOR_FILL_SCHEME`, `REPORT_COLOR_FILL_SCHEME`, `COLOR_BY_PARAMETER` | Ducts and pipes too, where the view takes them |
| Energy Settings, Energy Model, Systems Analysis | `SET_ENERGY_SETTINGS`, `REPORT_ENERGY_SETTINGS`, `CREATE_ENERGY_MODEL`, `RUN_SYSTEMS_ANALYSIS` | - |
| Path of Travel | `CREATE_PATHS_OF_TRAVEL`, `REPORT_PATHS_OF_TRAVEL` | - |
| P&ID Modeler | none | A separate Autodesk add-in with no public API found |

## Annotate, View, Manage, Collaborate, Modify, Export

### Annotate

| Ribbon tool | Heron | What is left, and what Revit's API allows |
|---|---|---|
| Aligned, Linear dimension | `CREATE_LINEAR_DIMENSION`, `CREATE_DIMENSION`, `DIMENSION_ROOMS`, `DIMENSION_ELEMENT_FACES`, `DIMENSION_VIEWS_BY_RULES` | - |
| Angular dimension | `CREATE_ANGULAR_DIMENSION` | - |
| Radial, Diameter, Arc Length dimension | `CREATE_RADIAL_DIMENSION`, `CREATE_ARC_LENGTH_DIMENSION` | Revit 2025 and later. Not possible before |
| Dimension Types | `SET_DIMENSION_TYPE`, `REPORT_DIMENSION_TYPES` | - |
| Spot Elevation, Spot Coordinate | `ADD_SPOT_ELEVATIONS`, `ADD_SPOT_COORDINATES`, `REPORT_SPOT_DIMENSIONS` | - |
| Spot Slope | none | Not possible: no create call |
| Detail Line | `DRAW_FAMILY_DETAIL_LINES`, `FILLET_LINES`, `OFFSET_LINE_CHAIN`, `REMAP_LINE_STYLES` | - |
| Region: Filled, Masking | `DRAW_FAMILY_FILLED_REGION` | In a project's view as in a family |
| Detail Component, Symbol | `PLACE_DETAIL_COMPONENTS` | - |
| Repeating Detail | none | Not possible to make a new one; one already drawn is copied with `COPY_ELEMENTS` |
| Legend Component | `PLACE_LEGEND_COMPONENTS` | From one the legend already holds. The first one is placed by hand |
| Revision Cloud | `ADD_REVISION_CLOUD`, `EDIT_REVISION_CLOUDS`, `LIST_REVISION_CLOUDS` | - |
| Detail Group | `GROUP_ELEMENTS` | Placing a detail group in a view: no call found |
| Text, Find/Replace | `CREATE_TEXT_NOTE`, `EDIT_TEXT_VALUES`, `SET_TEXT_TYPE`, `REPORT_TEXT_TYPES` | Spell Check: no call found |
| Tag by Category, Tag All, Room and Space Tag | `TAG_ELEMENTS_IN_VIEW`, `FIND_UNTAGGED_ELEMENTS`, `TAG_VIEWS_BY_RULES`, `ARRANGE_TAGS` | - |
| Material Tag, Multi-Category Tag | `TAG_MATERIAL_OR_MULTI_CATEGORY` | - |
| Area Tag | `TAG_AREAS` | - |
| Tag by Example (Revit 2027) | none | Named by the library research of 2026-12-21; not built, and its API not looked into |
| Beam Annotations | `ADD_BEAM_ANNOTATIONS` | - |
| Stair Tread/Riser Number | `PLACE_STAIR_TREAD_NUMBERS` | - |
| Multi-Rebar annotation | `PLACE_MULTI_REBAR_ANNOTATION` | - |
| Area, Path and Fabric Reinforcement symbol | `PLACE_REINFORCEMENT_SYMBOLS` | - |
| View Reference | `REPOINT_VIEW_REFERENCE`, `REPORT_VIEW_REFERENCES` | Not possible to place one; only to point it at another view |
| Keynote, Keynoting Settings | `REPORT_KEYNOTES`, `REPORT_KEYNOTE_FILE`, `LOAD_KEYNOTE_FILE` | Placing a keynote with its key: no reliable call |
| Arrowheads | `SET_TEXT_TYPE`, `SET_DIMENSION_TYPE` | Chooses one; making a new arrowhead: no call found |
| Insulation (detail) | none | No call found |

### View

| Ribbon tool | Heron | What is left, and what Revit's API allows |
|---|---|---|
| Visibility/Graphics | `SET_CATEGORY_VISIBILITY`, `SET_CATEGORY_GRAPHICS`, `OVERRIDE_GRAPHICS_IN_VIEW`, `SET_VIEW_WORKSET_VISIBILITY`, `DIAGNOSE_VISIBILITY`, `RESET_VIEW_GRAPHICS` | - |
| A link's display: by host view, by linked view, custom | `REPORT_LINKED_VIEW_USAGE` | Reads only. **Possible from Revit 2024**: `View.SetLinkOverrides`, custom from 2025. Not built |
| Filters | `CREATE_VIEW_FILTER`, `APPLY_VIEW_FILTER`, `SET_VIEW_FILTER_CATEGORIES`, `REMOVE_VIEW_FILTER`, `COPY_VIEW_FILTERS`, `REORDER_VIEW_FILTERS`, `TEST_VIEW_FILTER_MATCH` | - |
| Thin Lines | none | `ThinLinesOptions` allows it; a setting of the Revit window, not of the model |
| Show or Remove Hidden Lines, Cut Profile | none | No call found |
| Render | `OPEN_RENDER_DIALOG`, `SET_RENDER_SETTINGS`, `REPORT_RENDER_SETTINGS`, `APPLY_VISUAL_PRESET`, `SET_SUN_SETTINGS`, `READ_RENDERED_IMAGES` | The modeller presses Render: no call runs it |
| 3D View, Camera, Section Box | `CREATE_3D_VIEW`, `FRAME_ELEMENTS_IN_CAMERA`, `SET_VIEW_SECTION_BOX` | - |
| Section, Callout, Elevation | `CREATE_SECTION_VIEW`, `CREATE_CALLOUT`, `CREATE_WALL_ELEVATION`, `CREATE_ROOM_ELEVATIONS`, `REFIT_ROOM_ELEVATIONS`, `MOVE_VIEW_CUT_PLANE` | A reference section or callout is not built; `ViewSection.CreateReferenceSection` allows it |
| Plan: Floor, Ceiling, Structural, Area | `CREATE_PLAN_VIEW`, `CREATE_AREA_PLAN` | - |
| Plan Region | none | Not possible |
| Drafting View | `CREATE_DRAFTING_VIEW` | - |
| Duplicate View, Legends | `DUPLICATE_VIEWS` | A legend is made by duplicating one. The first legend in a model is made by hand |
| Schedule, Sheet List, View List, Material Takeoff, Note Block | `CREATE_SCHEDULE`, `ADD_SCHEDULE_FIELDS`, `SET_SCHEDULE_FILTERS`, `SET_SCHEDULE_SORT_GROUP`, `SET_SCHEDULE_APPEARANCE` | Graphical Column Schedule: no call found |
| Scope Box | `ASSIGN_SCOPE_BOX_TO_VIEW`, `SELECT_SCOPE_BOXES` | Not possible to make or resize one |
| Sheet, Title Block | `CREATE_SHEETS`, `SET_SHEET_TITLE_BLOCK`, `REPORT_SHEET_TITLE_BLOCKS` | - |
| Duplicate Sheet | `CREATE_SHEETS` | With its views, or its detailing, from Revit 2022.1 |
| Sheet Collection | none | **Possible from Revit 2025**: `SheetCollection.Create`. Not built. A set of sheets for printing is a different thing (`MANAGE_SHEET_SETS`) |
| Matchline, Guide Grid | none | No call found |
| Revisions | `CREATE_REVISION`, `EDIT_REVISION`, `DELETE_REVISION`, `MERGE_REVISION`, `REORDER_REVISION`, `SET_SHEET_REVISIONS`, `SET_REVISION_SETTINGS` | - |
| Viewports | `PLACE_VIEW_ON_SHEET`, `CENTER_VIEWPORTS_ON_SHEETS`, `REPORT_VIEWPORT_TYPES`, `SET_VIEWPORT_TITLE_LINE` | A panel schedule on a sheet is not covered |
| Switch, Close Windows | `OPEN_VIEW`, `ACTIVATE_DOCUMENT`, `CLOSE_VIEW_TABS` | Tile, Tab Views: no call found |
| User Interface (browser, properties) | none | `DockablePane.Show` and `Hide` allow it |
| View Templates | `APPLY_VIEW_TEMPLATE`, `REMOVE_VIEW_TEMPLATE`, `CREATE_VIEW_TEMPLATE_FROM_VIEW`, `SET_VIEW_TEMPLATE_CONTROL`, `COMPARE_VIEW_TEMPLATES`, `SET_DEFAULT_VIEW_TEMPLATE` | - |
| Temporary Hide/Isolate | `HIDE_ELEMENTS`, `ISOLATE_ELEMENTS`, `SHOW_ELEMENTS`, `HIGHLIGHT_VS_REST` | - |
| Crop Region | `SET_VIEW_CROP`, `SET_CROP_BOX_SETTINGS` | - |

### Manage

| Ribbon tool | Heron | What is left, and what Revit's API allows |
|---|---|---|
| Materials | `CREATE_STARTER_MATERIALS`, `SET_MATERIAL_PROPERTIES`, `SET_MATERIAL_APPEARANCE`, `REPLACE_MATERIAL`, `LIST_MATERIALS` | - |
| Object Styles | `SET_OBJECT_STYLE`, `LIST_CATEGORIES`, `CREATE_LINE_STYLE` | - |
| Project Information | `SET_PROJECT_INFORMATION`, `REPORT_PROJECT_INFORMATION` | - |
| Project and Shared Parameters | `ADD_PROJECT_PARAMETER`, `REMOVE_PROJECT_PARAMETER`, `LIST_PROJECT_PARAMETERS`, `REPORT_SHARED_PARAMETER_FILE` | - |
| Global Parameters | `CREATE_GLOBAL_PARAMETER`, `SET_GLOBAL_PARAMETER`, `REPORT_GLOBAL_PARAMETERS` | - |
| Transfer Project Standards | `TRANSFER_PROJECT_STANDARDS`, `TRANSFER_MATERIALS_BETWEEN_DOCUMENTS`, `TRANSFER_VIEW_FILTERS_BETWEEN_DOCUMENTS`, `TRANSFER_PROJECT_PARAMETERS_BETWEEN_DOCUMENTS`, `TRANSFER_OBJECT_STYLES_BETWEEN_DOCUMENTS` | - |
| Purge Unused | `FIND_PURGEABLE_ELEMENTS`, `DELETE_ELEMENTS` | - |
| Project Units | `SET_PROJECT_UNITS`, `REPORT_PROJECT_UNITS` | - |
| Fill Patterns, Line Patterns, Line Styles | `CREATE_FILL_PATTERN`, `CREATE_LINE_PATTERN`, `CREATE_LINE_STYLE` | - |
| Snaps, Line Weights table, Halftone, Detail Level map, Temporary Dimensions | none | No call found |
| Browser Organization | `REPORT_BROWSER_ORGANIZATION` | Reads only |
| Location, True North, Acquire and Publish Coordinates | `SET_PROJECT_LOCATION`, `REPORT_LOCATION`, `ACQUIRE_COORDINATES`, `PUBLISH_COORDINATES`, `CHECK_LINK_COORDINATES` | - |
| Rotate Project North, Relocate, Mirror Project | none | No call found |
| Design Options | `REPORT_DESIGN_OPTIONS`, `SELECT_BY_DESIGN_OPTION`, `SET_DESIGN_OPTION` | Making a set or an option, or accepting the primary: no call found |
| Phases | `REPORT_PHASES`, `SET_ELEMENT_PHASE`, `CREATE_PHASE_FILTER`, `REPORT_PHASE_FILTERS` | Not possible to make a phase |
| Selection: save, load, edit | `UPDATE_SAVED_SET`, `SELECT_FROM_SAVED_SET` | - |
| IDs of Selection, Select by ID | `READ_SELECTION`, `DESCRIBE_ELEMENTS`, `FILTER_ELEMENTS_BY_ID` | - |
| Warnings | `READ_MODEL_WARNINGS` | - |
| Macros, Dynamo | none | Out of scope: they run any code |

### Collaborate

| Ribbon tool | Heron | What is left, and what Revit's API allows |
|---|---|---|
| Worksets, Active Workset | `CREATE_WORKSET`, `RENAME_WORKSET`, `LIST_WORKSETS`, `SET_ELEMENT_WORKSET`, `SET_ACTIVE_WORKSET`, `CREATE_WORKSET_3D_VIEWS` | - |
| Editing Requests, Relinquish | `REPORT_ELEMENT_OWNERSHIP`, `SET_WORKSHARING_OWNERSHIP` | Heron never takes an element somebody else holds (Article 12) |
| Reload Latest, Sync with Central | `SYNC_WITH_CENTRAL` | The modeller's own clicks ([D-185](DECISIONS.md)). Reload Latest has no card on purpose |
| Copy/Monitor, Coordination Review | none | Not possible to make a monitor. Which elements are monitored can be read (`Element.GetMonitoredLinkElementIds`), and a card for it is not built. `COPY_ELEMENTS_BETWEEN_DOCUMENTS` copies from a link with no monitor |
| Interference Check | `FIND_CLASHES`, `CHECK_MINIMUM_CLEARANCE` | Heron's own clash test, not Revit's report |
| Show History, Restore Backup, Reconcile Hosting, Cloud | none | No call found. Sharing is never Heron's own step (Article 10) |

### Modify

| Ribbon tool | Heron | What is left, and what Revit's API allows |
|---|---|---|
| Align, Offset, Move, Rotate, Mirror | `ALIGN_ELEMENTS`, `OFFSET_ELEMENTS`, `OFFSET_LINE_CHAIN`, `MOVE_ELEMENTS`, `ROTATE_ELEMENTS`, `MIRROR_ELEMENTS` | - |
| Copy, Array | `COPY_ELEMENTS`, `COPY_ELEMENTS_BETWEEN_DOCUMENTS` | - |
| Trim/Extend to Corner | `TRIM_EXTEND_ELEMENTS` | - |
| Trim/Extend Single, Multiple | none | Setting the element's own line to the boundary allows it |
| Split Element | `SPLIT_MEP_RUN` | Ducts and pipes. Not possible for walls |
| Pin | `SET_PIN_STATE`, `SELECT_BY_PIN_STATE` | - |
| Scale | none | Not possible |
| Delete | `DELETE_ELEMENTS` | - |
| Join, Unjoin, Switch Join Order | `JOIN_GEOMETRY`, `REPORT_JOINED_ELEMENTS` | - |
| Cut, Uncut Geometry | `CUT_GEOMETRY`, `REPORT_GEOMETRY_CUTS` | - |
| Wall Joins | `SET_WALL_JOIN_TYPE`, `REPORT_WALL_JOIN_TYPE`, `DISALLOW_JOIN` | - |
| Split Face, Split with Gap | none | No call found |
| Paint | `PAINT_FACES` | - |
| Demolish | `SET_ELEMENT_PHASE` | - |
| Attach a wall's top or base | `ATTACH_WALLS`, `SHAPE_WALL_TOPS_TO_ROOF`, `REPORT_WALL_ATTACHMENTS` | Attaching from Revit 2025; shaping the top to the roof from 2022 |
| Match Type Properties | `CHANGE_ELEMENT_TYPE` | - |
| Create Similar | none | `UIDocument.PromptForFamilyInstancePlacement` allows it: the modeller then clicks the places |
| Measure | `MEASURE_DISTANCE`, `MEASURE_PERIMETER`, `MEASURE_ELEMENT_VOLUME` | - |
| Create Parts, Assembly, Group | `CREATE_PARTS`, `CREATE_ASSEMBLY`, `GROUP_ELEMENTS`, `UNGROUP_ELEMENTS` | - |

### File > Export and Print

| Ribbon tool | Heron | What is left, and what Revit's API allows |
|---|---|---|
| PDF, DWG, IFC, NWC, FBX, image | `EXPORT_SHEETS_TO_PDF`, `EXPORT_VIEWS_TO_DWG`, `EXPORT_MODEL_TO_IFC`, `EXPORT_MODEL_TO_NWC`, `EXPORT_VIEWS_TO_FBX`, `EXPORT_VIEW_IMAGE` | PDF from Revit 2022 |
| Export setups, print settings, sheet sets | `LIST_EXPORT_SETUPS`, `MANAGE_EXPORT_SETUPS`, `SET_EXPORT_SETUP_OPTIONS`, `SET_PRINT_SETTINGS`, `LIST_PAPER_SIZES`, `MANAGE_SHEET_SETS` | - |
| DGN, SAT, DWF | none | **Possible on every release** through `Document.Export`. Not built |
| STL, OBJ, STEP | none | **Possible** through `Document.Export`: STL from 2021, OBJ from 2022, STEP from 2025. Not built |
| gbXML | none | **Possible on every release** through `Document.Export`. Not built |

## Sources for the structural lines
- NewModelText (family only): https://help.autodesk.com/cloudhelp/2026/ENU/Revit-API-MainReference/files/html/f7a49b85-9b18-8546-6935-d76b784c9cfa.htm
- StructuralSettings: https://help.autodesk.com/cloudhelp/2026/ENU/Revit-API-MainReference/files/html/1d1b89be-c2ae-ca39-01ce-f5b01178fb1e.htm
- NewFoundationSlab removed 2023: https://forums.autodesk.com/t5/revit-api-forum/revit-api-creating-a-foundation-slab-in-revit-2023-and-later/td-p/12831251
- Steel elements SDK sample (2021): https://blog.csdn.net/weixin_44153630/article/details/123023231 ; https://cfanz.cn/resource/detail/nAAPALyNkXAGl ; AS API bolts/welds: https://help.autodesk.com/cloudhelp/2016/ENU/AdvSteel-API/files/GUID-0BC13443-7B8B-4393-A1D8-2F79476BB165.htm
- SteelElementProperties: https://revapidocs.com/2026/911b649a-d108-14a2-dc09-8e97d489c17d.htm ; steel numbering (UI): https://help.autodesk.com/cloudhelp/2027/ENU/Revit-DocumentPresent/files/GUID-03B93302-A74E-45A1-B37B-035C2B2A3D0D.htm
- StructuralConnectionHandler.Create: https://help.autodesk.com/cloudhelp/2026/ENU/Revit-API-MainReference/files/html/a3fe213c-d8bf-cb9c-c48d-d6eb601aa936.htm
- Precast API shop drawings: https://help.autodesk.com/cloudhelp/2023/ENU/Revit-StructEng/files/GUID-F4049C69-116C-414C-8BA2-7CFD4C748F54.htm ; ribbon: https://help.autodesk.com/cloudhelp/2022/ENU/Revit-StructEng/files/GUID-287AFCC7-DF8E-4CD0-8A31-CA0889D66360.htm ; numbering scope: https://www.autodesk.com/blogs/aec/2018/05/09/new-structural-precast-extension-for-revit-2019/
- Loads / cases / combinations: https://help.autodesk.com/cloudhelp/2018/ENU/Revit-API/Revit_API_Developers_Guide/Discipline_Specific_Functionality/Structural_Engineering/Loads.html
- Boundary conditions: https://help.autodesk.com/cloudhelp/2026/ENU/Revit-API-MainReference/files/html/db4e68f0-d06c-8207-98fb-83e84b3cb2d1.htm ; https://www.revitapidocs.com/2027/db4e68f0-d06c-8207-98fb-83e84b3cb2d1.htm
- Analytical model 2023: https://help.autodesk.com/cloudhelp/2023/ENU/Revit-Analyze/files/GUID-A1157199-4E27-41F9-BF45-53A5CD79E9A1.htm ; AnalyticalLink.Create: https://help.autodesk.com/cloudhelp/2026/ENU/Revit-API-MainReference/files/html/eea725bf-30dd-4aaa-5870-9ffa2f0c898c.htm
- ColumnAttachment: https://help.autodesk.com/cloudhelp/2026/ENU/Revit-API-MainReference/files/html/27944249-fe98-f6ef-ba85-6408535b2d0b.htm ; RebarCoupler.Create: https://help.autodesk.com/cloudhelp/2026/ENU/Revit-API-MainReference/files/html/52fc10f6-e5b0-0f47-20fa-90be57b48004.htm
- NumberingSchema / ReinforcementSettings: https://help.autodesk.com/cloudhelp/2026/ENU/Revit-API-MainReference/files/html/41b7c755-b580-71a4-fa3c-76ed4f4a326a.htm ; MultiReferenceAnnotation: https://jeremytammik.github.io/tbc/a/1021_multi_reference_annot.htm
- RebarShape.Create: https://help.autodesk.com/cloudhelp/2026/ENU/Revit-API-MainReference/files/html/dd926f0a-458d-d64d-1c85-07f3d2c68baa.htm
- Span direction: https://help.autodesk.com/cloudhelp/2026/ENU/Revit-API-MainReference/files/html/9f4d9bd1-0b6a-e0f0-113f-53230b722daf.htm ; https://www.revitapidocs.com/2025/d029779d-cc65-5ed5-5ff1-a7abab977dc6.htm
- Results Builder: https://forums.autodesk.com/t5/revit-api-forum/structural-analysis-toolkit-resultsbuilder-reviewing-stored/td-p/8778306
