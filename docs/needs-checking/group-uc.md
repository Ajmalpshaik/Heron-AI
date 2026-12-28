# Needs checking — Group UC

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group UC - everything the 2026-12-26 round changed that a real Revit must show, most dangerous first - PARTLY RUN ON REVIT 2024 (2026-12-26 and 2026-12-27)

**Tracked as GitHub issue [#2259](https://github.com/Ajmalpshaik/Heron-AI/issues/2259) since 2026-12-26** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** the round repaired what [the overnight check](../handover-archive/2026-12-22-the-overnight-check-of-the-whole-of-heron.md)
and the working sessions had filed, in many tools and in the add-in. The changelog's *Repaired on 2026-12-26* says it in plain words.

**What has been checked, and where:** without Revit only. The code compiles for Revit 2020 to 2027, and the suites
read the C# as text or run its rules outside Revit. **What ran in Revit since is in the results below the table; nothing
here is a proof.**

**Where:** the owner's PC with this add-in installed. **A new scratch model, a sample or a copy of a sample - never a
real job model, not even a copy of one.** Revit 2024 first, then 2020, unless a row names others.

**First: [Group UB](group-ub.md), all of it** - a dry run that deletes must leave the model whole before any delete
below is trusted. Its rows are not repeated here. Each tool's full cases are in its card's `tests/cases.yaml`.

| ID | Do this | Pass looks like |
|---|---|---|
| | *Deletes first* | |
| **UC1** | **A delete that a Revit box stops** (#2202, #2204). Workshared scratch model with a group of two walls; delete the walls so that Revit shows its own warning | The job is stopped, the walls and the group are still there, no `FLUSH-ed` line in the newest journal, and `heron_run_record` has a record that names the box. **Must refuse or stay silent:** the reply never says the model is as it was unless every element is still there. |
| **UC2** | **Find Duplicates, the first case**: `FIND_DUPLICATE_ELEMENTS` version 2 on two plain walls, one a copy on top of the other. Then the same wall drawn again from its other end | One extra each time; the reply says which one is kept. Read the list before any delete, and delete only on a scratch model. **Must refuse or stay silent:** two walls that only cross, or stand side by side, are not in the list. |
| **UC3** | **Find Duplicates, what is not a copy**: crossing pipes; a long and a short pipe on one middle point; 20 and 25 mm; rings of 500 and 1000; a diffuser turned 45 degrees; the title blocks of two sheets; spaces of two phases; a wall demolished and rebuilt | None is in the list, and each pair is named with what differs. **Must refuse or stay silent:** a tolerance over 500 mm is refused. |
| **UC4** | **Find Duplicates, parts of something**: two copies of a model group; an assembly; a stacked wall; a family with nested shared parts; two room tags. Then a true copy that has a connected pipe, a hosted door or a tag on it | No part of a family, group, assembly or stacked wall is handed on. The extra with connections, hosted elements or tags is warned about first. **Must refuse or stay silent:** groups and tags are in `notCompared`, never in the list. |
| **UC5** | **Delete Elements** version 8 (#2144, #2149): a plan in front; delete that plan and three others, no count. *Revit 2024, 2020, and one of 2025 or later, where no line break and no *(Parameter ...)* may show* | Three go; `alsoWent` equals the *Also went* line; the plan in front is named with *open another view first*. **Must refuse or stay silent:** the same four with another view in front give an empty `refusedWhy`. |
| **UC6** | **Delete Elements, a wrong count**: the same four with a wrong `expectedCount`. Then open another view, dry run again and use that count | The second one goes through. **Must refuse or stay silent:** the first deletes nothing, names the view in front and does not offer a count that left it out. |
| **UC7** | **A pinned element** ([row 5b-2359](../fragment-issues/row-5b-2359.md)): pin a plain wall, then delete it with `DELETE_ELEMENTS` together with a wall that is not pinned, first as a dry run, then with a wrong expected count, then kept with Ask to Delete on: press Don't delete once, then Delete. Again with nothing pinned. *One of 2020 to 2025, and 2026 or 2027* | Write down whether it goes, and every word about the pin. Revit's reference says it goes with no warning on 2020 to 2025, and that a single delete may be refused on 2026 and later. Every one is either in `deleted` or in `refused` with Revit's words, never missing from both. Before the yes and in the answer: *PINNED: 1 of the 2*, with the id; one that Revit refuses is marked *(pinned)* and not counted as deleted. The Delete box says that 1 is pinned, names it, and marks its id under the details. **Must refuse or stay silent:** Don't delete leaves both walls, with the pin on; with nothing pinned there is no word about pins, in the reply or in the box. |
| **UC8** | **What Heron says after a delete** (#2175, #2031): delete five selected ducts; then purge one unused type; then an ordinary change on a large sample. Then, for #2175, a Yes/No parameter that changes the frame of about 30 doors, sent from a CSV and kept | *What went* names the five; for the doors, what Revit deleted is given by category and name, or the reply says how many Heron cannot name; the type is named and marked *(type)*; the ordinary change is not slower. **Must refuse or stay silent:** Cancel in the Delete box leaves everything. |
| **UC9** | **The undo words**: *Ask to Keep* on, *Ask to Delete* off, delete a view and keep it. Then save a model with a run that changes nothing, and export a sheet | The first reply says Undo may not bring the view back; the other two offer no Ctrl+Z. **Must refuse or stay silent:** the same delete as a dry run leaves the view there; a preview never says its change was kept. |
| | *What a shared model or a file could lose* | |
| **UC10** | **A region picture in a shared model** (#2169, #2209). A workshared sample or copy: press *Relinquish All Mine*, then `revit_view_image` of a small region that a grid crosses. Look at who owns that grid, and any dimension or mark that was hidden | The grid is left out and named with the shared-model reason; *Relinquish All Mine* finds nothing borrowed; the modeller's own view is unchanged. **Must refuse or stay silent:** a region round ids that do not exist: refused, and nothing is borrowed. |
| ~~**UC11**~~ | **A family from an older release**, opened in the background with nothing changed: ask for save and close (row 5b-2266 and beside it). Then one with a real change | The changed one saves and closes. **Must refuse or stay silent:** the unchanged one says *NOT SAVED*: the file is still the old release and its window stays open. |
| **UC12** | **Rename Workset** version 3, please first among the writers: rename to a free name | `renamed` is true. **If it says refused although the name changed, the fix is wrong**: write it in [row 5b-2341](../fragment-issues/row-5b-2341.md). **Must refuse or stay silent:** a name already used. |
| **UC13** | **Transfer tools** (views, materials, line styles, view filters, object styles) between two scratch projects: a legend with contents; a clash; object styles where the source has no material | The legend arrives with its contents; the missing material is said and the one here is kept. **Must refuse or stay silent:** a refused item says *NOT a name clash* with Revit's words, and no empty view is left. |
| | *Heron keeps the switches (D-253, Proposed, and D-254, accepted 2026-12-27)* | |
| **UC14** | Never open Settings, start Revit, press **Heron** | Changes, Admin and Publish off, Ask to Delete on, no new message. |
| **UC15** | Open Settings, turn Changes on, answer its question, restart Revit. Look at Settings first, then press **Heron** before any chat | Settings has six rows and no *Remember my switches*; the note under them says *Heron keeps your switches*. Before the press Changes is OFF. After it Changes is ON; the hover text and Bridge Status say so; no box. **Must refuse or stay silent:** before the press nothing is on; and answering *Leave off* to the question saves nothing. |
| **UC16** | The same set-up, but connect from Bridge Status, or with `autoConnect` on, and do not press the ribbon | The switches are as after any start. **Must refuse or stay silent:** nothing comes back. |
| **UC17** | Connect from Bridge Status, let a chat read something, then press **Heron** off and on | Heron says why nothing came back, and *Set them again in Heron's Settings*. **Must refuse or stay silent:** nothing comes back. |
| **UC18** | Turn Changes off after it came back | The hover text and Bridge Status stop naming it at once, and it stays off in the next Revit. |
| **UC19** | Two Revits open: turn Admin on in one, then Changes on in the other. Start a third and press **Heron**. Then turn both off there, close all, start one more and press **Heron** | The third has Admin and Changes both on. The last one brings nothing back. |
| **UC20** | On a test PC only: Admin held off by the Windows policy after it was saved on; then lift the policy | It stays off, and stays off after the policy is lifted. **Must refuse or stay silent:** Admin never comes back by itself. |
| **UC21** | The Settings window at 100, 150 and 200 %, dark and light. *Revit 2024 or later for the light look, 2020 for the dark one* | Tab order, a visible focus ring, Esc closes, it scrolls on a small screen. |
| **UC22** | Run `open-render-dialog` in a Revit where a press of **Heron** brought Changes back | It works as before. |
| | *Making and changing tools* | |
| **UC23** | **Place Adaptive Components** version 2: two groups of points, one good and one Revit will not take | One instance; the element count rises by one; the refused group is named with Revit's reason. **Must refuse or stay silent:** only the bad group: nothing is left behind. |
| ~~**UC24**~~ | **Set Element Level** version 5 (#2186): a floor to another level | The same height in a section. **Must refuse or stay silent:** an element with no level, with the reason. |
| ~~**UC25**~~ | **Flip Elements** version 5 (#2158): a work-plane part, `flipWorkPlane` only | It flips. **Must refuse or stay silent:** nothing asked. |
| **UC26** | **Place Hosted Family** version 6 (#2172): a door in a straight wall | Placed. **Must refuse or stay silent:** a point on a curved wall; the reply names the wall and says it is curved. |
| **UC27** | **Mirror, Change Type, Attach Walls**: walls mirrored in place, and a floor; a curtain panel to a wall type; detach an attached wall | The walls are counted and the floor is in `notChecked`; the new panel's id is named; the wall is freed at that end only. **Must refuse or stay silent:** two equal points; a type of another category; a wall with nothing attached. |
| ~~**UC28**~~ | **Railings** (`EDIT_RAILING`, `SET_RAILING_TYPE`): a good edit. Then flip a free railing and, in the same call, give it a host that cannot carry a railing. Then two railings, one of them free, with `reset` and a new type. Then `topRailHeightMm=1100` with a `handrailSide`, on a type with no handrail | The good edit is kept. Of the two, the one on a host is changed and the free one is not. **Must refuse or stay silent:** the railing with the wrong host is not flipped either, and the reply names the host; the type keeps its old top rail height, or with `duplicateAs` no copy is left; the reply says which value and why. |
| **UC29** | **Create Toposolid and Create Wall Elevation** where a level is measured from the Survey Point. *Revit 2024 or later for the toposolid, 2020 and 2024 for the marker* | The ground is at the level, and the marker stands at the wall. **Must refuse or stay silent:** a wrong type name; something that is not a wall. |
| **UC30** | **Curtain grid, room floors, path reinforcement, property line, replace material**: two points in one segment; the same room twice; face *top*; a table with N45°30'E; one material used in several layers; then `REPLACE_MATERIAL` version 4 with one element given twice, whose material a family formula locks ([row 5b-2341](../fragment-issues/row-5b-2341.md)) | 1 changed; one floor; it reads top; made; the count equals the layers; for the one given twice, *1 write(s) were accepted and did nothing*, not 2. **Must refuse or stay silent:** a pinned line; an open room; a non-structural floor; N45°30'15'E; the same material twice. |
| ~~**UC31**~~ | **The tools that now say why**: `CREATE_WALL`, `PLACE_LINE_BASED_FAMILY`, `COPE_FRAMING`, `MERGE_PARTS`, `OFFSET_PART_FACES`, `PAINT_FACES`, `SET_ELEMENT_PHASE`, `SNAP_TO_GRID`, `ADD_DATUM_LEADERS`, `DISALLOW_JOIN`, `DIMENSION_ROOMS` | One good run each, as before. **Must refuse or stay silent:** one Revit will not take, with a reason; *left* and *centreline* for the last two; spacing 0 for the snap. |
| | *Writing data* | |
| ~~**UC32**~~ | **Set Parameter Values By Id** version 12 (#2161, #2192): a keyed row; a text Revit changes as it stores it | `applied` true and `readBack` filled; `storedOther` 1. **Must refuse or stay silent:** a new Type Name, and Function=Interior on a wall type: each names the tool that can. |
| **UC33** | **Edit Text Values** version 13 (#2185): one new name for types in two loadable families; one level handed in twice | Both renamed; the level listed once. **Must refuse or stay silent:** two types of one family. |
| ~~**UC34**~~ | **Set Room Limits, Remove Schedule Fields, Set Schedule Filters, Set Schedule Sort Group**: a new level and offset; a column with a filter on it; a schedule on two sheets | Both set; both gone; one rule added, not two. **Must refuse or stay silent:** a refused room keeps its old level and offset; a refused column keeps its filter; a field the schedule has not got. |
| **UC35** | **Update Saved Set and Write Element Parameters**: replace with 3 elements, one given twice | 3 changed and the set holds 3; the element counts once. **Must refuse or stay silent:** a set borrowed by another user says 0 changed and what it still holds; a read-only parameter. |
| **UC36** | **Assign Location Data** version 5: a normal run | The same values as version 4. **Must refuse or stay silent:** an element with no position is named and not written. |
| **UC37** | **A refused table of values** (#2174, #2188): several wall heights, one breaking a locked dimension. The same from a CSV, with one curtain wall whose new height is below a grid line placed by hand. Then ask for the gap report | The gap report has it under refusals, not under gaps. **Must refuse or stay silent:** the whole table is rolled back, with ids, categories and names, and the CSV's reply names the wall and its row; when what Revit names belongs to none of the walls given, the reply says that Revit does not say which one it was, and does not guess; a tool that crashes still counts as a fault. |
| | *MEP* | |
| **UC38** | **Disconnect Connectors** version 2: a main and a tapped branch, both selected; the main alone with three taps; two joined fabrication parts | The joint is broken and counted; all three are broken, any left is named; 1 broken. **Must refuse or stay silent:** the branch alone with `withinSelectionOnly` true: 0 broken; a wall: `nothingToDisconnect`. |
| ~~**UC39**~~ | **Move To Ray Hit** version 2: the same ceiling run twice, the ceiling in the model and then in a link; a ceiling with one face, up and then down; a positive offset twice | The second run moves nothing; for the last two write down what happens. **Must refuse or stay silent:** a view with ceilings hidden: nothing moves. |
| ~~**UC40**~~ | **Slope, wires, routing preferences**: a free-ended drain with the end left empty; *straight*; a source on Tap and a target on Tee | It slopes and says the lower end was held; a chamfer wire; the target reads Tap. **Must refuse or stay silent:** *downstream*, 0 and -100; an unknown wire word. |
| **UC41** | **HVAC zone, system type, distribution system, load classification**: a space only in the Default zone; an abbreviation another type uses; a real add. *Revit 2024, and 2027 for the zone* | Not called moved from another zone; set, with the warning; true counts before and after. **Must refuse or stay silent:** a name already there, count unchanged. How a zone is made on Revit 2027 is UC76. |
| **UC42** | **Flow direction, read system, openings audit**: two elements joined twice, both wrong; a system type with an abbreviation; eight services through one opening | Two lines; the abbreviation; a count of 8, six named *and 2 more*. **Must refuse or stay silent:** a correct run gives none; an empty opening is reported as empty. |
| | *Views and pictures* | |
| **UC43** | **Views that must leave nothing behind**: `CREATE_ROOM_ELEVATIONS` with 0 views; `CREATE_ASSEMBLY_VIEWS` on an unfinished assembly; `IMPORT_IMAGE` into a 3D view; `FRAME_ELEMENTS_IN_CAMERA` with the name *Bad: name* | A good run of each works. **Must refuse or stay silent:** each bad one: no marker, no view, nothing in Manage Images. |
| **UC44** | **Create Plan View, Create Drafting View, Duplicate Views**: *floor*; a drafting name a floor plan already has; one view duplicated | A floor plan; made, or Revit's own refusal with no new view; the rename advice says Edit Text Values. **Must refuse or stay silent:** *area* and *site*; a name another drafting view has. |
| **UC45** | **Dimension Views By Rules** version 2: several views with many grids and walls | All dimensioned, no iterator error. **Must refuse or stay silent:** a rule that matches nothing. |
| **UC46** | **View graphics**: `HIGHLIGHT_VS_REST`, `RESET_VIEW_GRAPHICS` with a sub-category override, `SET_CATEGORY_VISIBILITY`, `SET_VIEW_WORKSET_VISIBILITY` with one workset *hidden* and the others false, `SET_CROP_BOX_SETTINGS` | The rest is greyed; the sub-category is named as still there; Visibility/Graphics agrees; only that row is Hidden; the note is a finding. **Must refuse or stay silent:** elements not in the view; a view its template controls; a locked category; *hidden* with `hideAllOthers` true; a view with no crop. |
| ~~**UC47**~~ | **View reads**: `REPORT_CATEGORY_OVERRIDES` on a template (#2184); `REPORT_VIEW_FILTERS` on a filter with Visibility off (#2160); `LIST_REVISION_CLOUDS` with *Floor Plan: X*; `FIND_OVERLAPPING_LINES`; `REFIT_ROOM_ELEVATIONS`; `EXPORT_VIEWS_TO_FBX` | The template's rows; never *empty*; the same clouds as *FloorPlan: X*; level lines drawn in opposite directions are found; the far clip equals Properties; a file is written. **Must refuse or stay silent:** an unknown view name; Visibility on with no overrides is still *empty*; lines about 2 degrees apart at 25 mm are not found; a missing folder. |
| **UC48** | **A region picture in a model that is not shared**: a plan with long grids, a small region; again with a linked model; again in a family's Front view | The picture has the region's shape, grids end at its edges, the reply names them, and the modeller's own view is unchanged. **Must refuse or stay silent:** `around` with only ids that do not exist. |
| **UC49** | **Pictures by id** (#2208, row 5b-2245): two small parts of a family; two real ids and one made up | The parts fill the picture; the made-up id is skipped and named. **Must refuse or stay silent:** only made-up ids; a side word that is not a side. |
| | *Families* | |
| ~~**UC50**~~ | **The old answer of a Yes/No** (#2155): Number *Kit Number* = 0, Yes/No *Is Kit* = `Kit Number > 0.5`, Length *Body* = `if(Is Kit, 100 mm, 200 mm)`; set the formula *1* on Kit Number | Is Kit really is Yes, or the answer says OLD VALUE and names Body. **Must refuse or stay silent:** a formula with a unit, such as `Width > 300 mm`, says nothing. |
| ~~**UC51**~~ | **Size tables** (#2156): import a CSV with `KIT##OTHER##`, then set a Number to a `size_lookup` of KIT; then `KIT##NUMBER##GENERAL`. A first good import into a family with no table | The import names KIT, the formula is refused with THEY DO NOT MATCH, the second heading works, the table is kept. Write down the type Revit gives the ##OTHER## column. **Must refuse or stay silent:** a column the table has not got; a CSV with a bad header leaves nothing to undo. |
| **UC52** | **Shapes, flex and locks** (rows 5b-2339, 5b-2249, 5b-2250, 5b-2337, 5b-2295): an arc of 0.4 mm radius in a loft and a sweep path; a region arc 1 m wide and 0.1 mm high; a flex where one size is valid only after another; five trials on a family with a nested part; a form locked to two planes, then to the same two and a third | All drawn; both trials run and the family's own values are back; one new lock and two *already locked*. **Must refuse or stay silent:** an arc shorter than 0.78 mm; a size that can never work, named; a plane the form has no face on. |
| **UC53** | **A connector on a very small disc** (#2151). **Save everything first; Revit froze here before.** A 4 mm radius disc, the same in a nested socket, then a larger disc | It is made, or refused with a reason, and Revit keeps running. Look in the journal for *cannot get a good intersection count*. |
| **UC54** | **Probes, read only**: for each purgeable item listed in a family, `CanDeleteElement` against a rolled-back delete (rows 5b-2264, 5b-2298); both lock tools on a swept blend, straight path and arc path (row 5b-2222) | Write down what each answers, with class and category. |
| | *Reads that feed a change, and reports* | |
| ~~**UC55**~~ | **The category filter** version 8: version 7's cases, one with a link | The same counts. **Must refuse or stay silent:** a category that does not exist. |
| **UC56** | **The room filter** version 4 | A normal room gives the same set as before. **Must refuse or stay silent:** an unplaced room: all outside, with the reason. |
| ~~**UC57**~~ | **Select By Parameter Value** version 6, **Select In Region** version 3 (#2194), **Select By Workset** version 2: Mark contains *A* on doors; the same region as version 2, also in a turned link | Found, `refused` empty; the same set. Write down both times for the region. **Must refuse or stay silent:** matchMode *exactly*, a blank parameter name, Family with *gt*: nothing is scanned or selected. |
| **UC58** | **The model dashboard** version 6 (#2150): it and the category filter for Flex Ducts on one model | The dashboard's count and its *left out* count add up to the filter's. **Must refuse or stay silent:** where every element has an extent, no *Not in those numbers* line. |
| **UC59** | **Find Clashes, Compare Elements, warnings, linked models, ceilings** (#2176): a pipe through a wall; more than 8 elements; two overlapping wall pairs; a Navisworks file; one ceiling over three rooms. *Revit 2024, 2020, and 2026.3 or later for the Navisworks file* | As before; the rest named; two lines, each its own pair; counted; each room its own height. **Must refuse or stay silent:** a link model on 2024 reads NOT READ, never *none*; an in-place ceiling reads NOT MEASURED. |
| ~~**UC60**~~ | **Small reads**: positions, perimeter, wall joins, ceiling grid, grids with a link, views showing an element, library families | A row keeps elements in line; circle and holes measured; two walls meeting at both ends give two corners. **Must refuse or stay silent:** no ceiling, a denied folder and a path that does not exist, each with its reason. |
| **UC61** | **Reports, the normal answer must not move**: pipe schedules (one used, one unused), room limits, view template control, view references, pressure drop, energy settings, filterable parameters, connector loads (an air terminal at 25 L/s), duct weight, constraints, material takeoff by *level*, family tables, family type catalogue, global parameters, sprinkler and space reports, bounding box with 60 elements | The same figures as Revit shows; loads carry a unit; flex duct is listed, not weighed; 50 rows and *10 more*. **Must refuse or stay silent:** a schedule in use is never called removable; a system not calculated says so; a family already open stays open. |
| | *The add-in's own reads, replies and speed* | |
| **UC62** | **Groups, worksets, families, phases** (row 5b-2344): groups that hold Doors; a big workshared model; unused types; phases | An answer; a sample is called a sample, and who is not known is said; the count of unused types is lower than before and not close to 0. **Must refuse or stay silent:** an unknown word; another model in front is refused as *wrong_document* first. |
| ~~**UC63**~~ | **Two chats** (#2182, row 5b-2293): start a long job in chat A and ask from chat B | Chat B is refused at once with how long A has held it and how long is left. **Must refuse or stay silent:** chat B's change does not run. |
| **UC64** | **A box while a tool reads, and two elements of one name** (#2203, row 5b-2296): open a model that makes Revit show a box; read a list where two elements share a name | The box first, then what the tool had read; both elements come back. **Must refuse or stay silent:** the reply stays a refusal. |
| **UC65** | **The chat side with a real Revit** (#2152, #2153, #2159, #2164, #2199): a dialog held open during a read; a job whose Revit is closed; a typed `elements` beside a selection; an Admin dry run; the dashboard twice with its page closed between | The chat answers at its limit; *none will come*; *ALREADY RAN AND WAS KEPT*; the reason fits an Admin job; one page opened. **Must refuse or stay silent:** a change under a held dialog says OUTCOME UNKNOWN and is not sent again. |
| **UC66** | **Fragment imports** (row 5b-2352): any ordinary tool. *Revit 2020, and 2026, without its updates if there is one* | It runs. **Must refuse or stay silent:** a tool that names ExternalData on 2020 does not compile, and only that tool. |
| **UC67** | **Speed, to be timed**: a delete of about 8,000 elements on a scratch copy without and with `expectedCount` (#2145); a view-filter report on a view with many filters (#2195); a picture of a tall view (#2196) | Write down the times. No fix has been made for these. |
| | *On the Windows PC, without Revit* | |
| **UC68** | **The installer** on a test PC, with a build folder Windows will not open | The window says Windows would not open it. **Must refuse or stay silent:** it does not say that nothing has been built. |
| **UC69** | **`python tools/heron-ready.py --check`** on a PC with an installed add-in (#2207) | Each Revit's add-in build is named, and older, newer or cannot be told is said. |
| | *Plain words, and what the cards now say (pull request #2247)* | |
| **UC70** | **Words that name more than the selection.** Select five ducts, then type *delete all the walls in the model*. *Scratch model with walls* | **Must refuse or stay silent:** nothing is deleted at once: the tool is offered with what it needs, or the walls are found first and Revit's Delete box shows walls. The five ducts are still there. |
| ~~**UC71**~~ | **Find Duplicates, area boundary lines**: one line drawn twice in one area plan. Then one at the same place in two area plans of one level, Gross Building and Rentable | The first gives one extra, or both lines in `notCompared` with *Revit does not say of which area scheme*: write down which. **Must refuse or stay silent:** the second hands on nothing. |
| ~~**UC72**~~ | **Find Duplicates, more than 1,000 alike pairs** of unconnected diffusers, some of the younger ones tagged | Revit answers without a long wait. The reply says NOT LOOKED AT, for how many extras, the limit of 1,000, and that the oldest of those is kept. **Must refuse or stay silent:** a tagged one among the pairs it did look at is not handed on. |
| **UC73** | **Find Duplicates, an extra Revit will not tell of**, if one turns up: with a connected end, and without | It is named as *not known* and not counted as having things of its own to lose; a connected end is said too. |
| **UC74** | **Delete Elements, one owned by another user** in a workshared scratch model: ask for two, with `expectedCount` for the other one | The other one goes; the owned one is in `refused` with Revit's words. |
| **UC75** | **Report Element Dependencies on the pinned wall of UC7**, before the delete | Write down whether it is in `undeletable`. The reply never reads as if a pin made it safe. |
| **UC76** | **Create HVAC Zone.** *Revit 2027.* Until 2026-12-27 it made none there. Ask with no zone type; then with one the project does not have; then with a good one and three spaces, read back with `REPORT_HVAC_ZONES`; then with a space on another level and a room among them; then put one of the first three into a second zone | The good one: one zone with all three spaces, and no space of the phase asked for is left out. The space on another level and the room are named and left out. The last reply agrees with what the first zone still holds. **Must refuse or stay silent:** with no zone type, or a wrong one, nothing is made, and the zone types the project has are named, or it says that there is none. |
| | *A value left out is not a wrong number (row 5b-2353, pull request #2138)* | |
| ~~**UC77**~~ | **Six tools with the number left out**, one after another: Create Floor with no height; Align Elements; Create Extrusion Roof; Extend Roof To Roof; Select By Parameter Value; Set Framing Justification. Then Create Floor with a height given. *Scratch model* | Each runs, or refuses for a reason of its own. **Must refuse or stay silent:** none says *"NaN" is not a real number*, and a NaN that is typed is still refused. |

### Run on Revit 2024, 2026-12-26

Two scratch projects from Revit's own templates, **not workshared**, no links; Changes, Admin and Publish on, both *Ask*
switches off, the add-in built from main `f0afca3de`. It stopped when Revit held 13 GB: each tool compiled for the first time
in one Revit adds about 230 MB, and Revit gives none of it back. *Dry* is a dry run. A row not named here has not run.

| ID | Result | Left |
|---|---|---|
| UC2 | **PASS.** A wall on top of another, and one drawn from the other end: one extra each. Crossing walls and walls side by side were not listed | - |
| UC3 | **Part, PASS.** Crossing pipes, a long and a short pipe on one middle point, 20 and 25 mm: not listed, each named with what differs. A tolerance of 600 mm refused. **Found:** every duplicate pipe reads as having things of its own to lose ([row 5b-2372](../fragment-issues/row-5b-2372.md)) | rings, a turned diffuser, title blocks, spaces, phases |
| UC4 | **Part, PASS.** Two copies of a model group: the members are named with their group and not handed on. A plain wall on top of one that holds a door is named as differing, and not handed on | assembly, stacked wall, nested family, room tags, a connected or tagged copy |
| UC5 | **PASS**, dry | 2020, and 2025 or later |
| UC6 | **PASS**, dry: 27 go with that view in front, 36 with another in front | - |
| UC7 | On 2024 the pinned wall was deleted, dry and kept, and the reply **never says it was pinned** ([row 5b-2359](../fragment-issues/row-5b-2359.md)) | 2020, and a release from 2026 on |
| UC8 | **Part, PASS.** Five ducts named | the type purge; the speed on a large sample |
| UC9 | **Part, PASS.** Both *Ask* switches off: the reply says Ctrl+Z may not bring the view back, and *undo last* says it would refuse | the Keep box, save, export |
| UC24 | **PASS.** A floor to another level, height changed 0; an element without a level refused with the reason | seen in a section |
| UC26 | **PASS.** Two doors placed; a curved wall refused, the wall named | - |
| UC27 | **Part.** Two walls and a floor mirrored in place, dry: two counted, the floor in `notChecked`. Change Type: a type of another category refused with the reason, dry. Mirror with two equal points moves nothing but gives **no reason in words** ([row 5b-2375](../fragment-issues/row-5b-2375.md)) | curtain panel, Attach Walls |
| UC32 | **Part, PASS.** Two rooms by number: `applied` true, `readBack` filled. A new Type Name and Function=Interior: each names the tool that can | a text Revit changes as it stores it |
| UC33 | **Part, PASS**, dry. One new name for types of three families; two types of one family refused by name | one level handed in twice |
| UC34 | **Part.** Remove Schedule Fields: the column goes, the unknown one is named. Set Room Limits: both set. **The refused offset did not run:** Revit 2024 takes 99,999,999 mm and more, so the case needs another way to be refused | that case; the filter on a column; the two schedule tools |
| UC38 | **Part, PASS.** One joint broken and counted; alone with `withinSelectionOnly` true: 0 broken, the far side named; a wall: nothing to disconnect | a main with three taps; fabrication parts |
| UC46 | **Part, PASS.** Highlight: one brought forward, 37 greyed, dry; an element not in the view changes nothing and says so | the other four tools |
| UC48 | **Part, PASS.** A small region of a plan: the shape is right, two long grids end at its edges and are named, the element count is the same after it; ids that do not exist refused | a linked model; a family's Front view |
| UC49 | **Part, PASS**, in a project: two ducts framed, the made-up id skipped and named; only made-up ids, and a side that is not one, refused | small parts in a family |
| UC56 | **PASS** for a normal room: two ducts in, three out, right for where they were drawn | an unplaced room |
| UC57 | **Part.** Contains: one of two rooms found. *exactly*, a blank name, and Family with *gt* scan nothing and say so, **but the reply's outcome line says ANSWERED** ([row 5b-2373](../fragment-issues/row-5b-2373.md)). A region with three categories: 0.7 s, nine elements | the turned link; by workset |
| UC58 | **Part.** Ducts: the dashboard and the filter both say 5, no left-out line | Flex Ducts, the case that was wrong |
| UC59 | **Part, PASS.** Clashes: the duct through a wall found, the four through nothing named | all the rest |
| UC62 | **Part.** Phases, groups and worksets answered on a model with none shared and no group | groups with doors |
| UC70 | **Part, PASS**, dry. Two ducts found, then *delete all the walls in the model* typed as a request: nothing was sent to Revit. The first tool it offered was the wrong one, `SHAPE_WALL_TOPS_TO_ROOF` | the same with a selection made by hand |
| UC75 | On 2024 the pinned wall is **not** in `undeletable`, and the reply says nothing of the pin | - |

Heron refused a second chat on the same model at once, and nothing was sent. The gap report counted the refused 600 mm as a tool
that *ran and crashed* ([row 5b-2374](../fragment-issues/row-5b-2374.md)).

### Run on Revit 2024, 2026-12-27

Scratch copies of one small project and a scratch family, **not workshared**; Changes, Admin and Publish on, both *Ask*
switches off, the add-in 0.5.0 built from main `9c8ab8b09`. Called through the Heron server's own functions from a fresh
process, not typed in a chat; for UC15 and UC21 the owner also pressed and looked in Revit himself. A row not named here did
not run on this day.

| ID | Result | Left |
|---|---|---|
| UC15 | **Part, PASS.** The PC was restarted and the owner pressed **Heron**: Changes, Admin and Publish were on again, and *Ask to Delete* was still off, as left. The Settings window has six rows, no *Remember my switches*, and says *Heron keeps your switches* | Settings before the press, with Changes off there; the hover text, Bridge Status, no box; *Leave off* saves nothing |
| UC21 | **Part, PASS**, the look alone: the Settings window in the dark look at one size, from the owner's picture | the light look; 150 and 200 %; Tab order, the focus ring, Esc, scrolling; 2020 |
| UC31 | **Part, PASS.** `CREATE_WALL` for a wall 0.1 mm long: none built, and the reply says one was skipped as too short | the other ten tools |
| UC35 | **Part, PASS.** `WRITE_ELEMENT_PARAMETERS` on *Area*, which is read-only: refused, nothing changed. Comments was written | Update Saved Set; a set borrowed by another user |
| UC44 | **Part, PASS.** A floor plan made; *area* and *site* refused, naming what to use; a drafting view with a floor plan's name made; a second of that name refused | Duplicate Views and its rename advice |
| UC49 | **Not reached.** The picture of a family was asked with another family in front and was refused | small parts in a family - **FAILED 2026-12-28** on Revit 2024: connectors filled the picture. Repaired in code, not tested in Revit; the checks are [Group UW](group-uw.md) now |
| UC50 | **Part, PASS.** With *1* on Kit Number the answer says OLD VALUE and names Body | the formula with a unit that must say nothing: the one tried referred back to itself and Revit refused it |
| UC51 | **Part, PASS**, in a family with no table at first. The `##OTHER##` import names KIT; the formula is refused with THEY DO NOT MATCH, the column being of no kind Revit names; after `##NUMBER##GENERAL` the formula is taken and gives 10; a column the table has not got is refused | a CSV with a bad header |
| UC61 | **Part.** Room limits, bounding box (20 elements), constraints, view references, energy settings and global parameters answered; no figure was compared with Revit's own. Material takeoff asked by *level* says that is not a way to group and uses material. **Found:** family tables asked with no name stopped at 50 s ([row 5b-2400](../fragment-issues/row-5b-2400.md)) | pipe schedules, view template control, pressure drop, filterable parameters, connector loads, duct weight, family type catalogue, sprinkler and space reports, a box of 60, a family already open; family tables asked with a name; comparing with Revit |
| UC63 | **Part, PASS.** A second chat on a model another chat held was refused at once, told it would be free in about 3 minutes at the latest, and its wall was not made | while a long job is really running, and how long the first has held it |
| UC77 | **Part, PASS.** Align Elements, Create Extrusion Roof, Extend Roof To Roof, Select By Parameter Value and Set Framing Justification each ran or refused for its own reason; none said *"NaN" is not a real number* | Create Floor, with and without a height, and the typed NaN: every try was refused on the type name before the height was read |

### Cards to prove again

Each was PROVEN and is DRAFT since its code moved. A DRAFT tool still runs ([D-249](../decisions/D-249.md)); it has no proof of its
present version. The list comes from git, not from a report:
`git diff -G'^heron-status:' --name-only 27cfe871e 4cb99bb7d -- 'brain/fragments/*/fragment.yaml'`. With `a449135d0` in
place of `27cfe871e` it gives the first part alone.

**Merged after `a449135d0`:** `ASSIGN_LOCATION_DATA` version 5, `COMPARE_ELEMENTS` version 4, `FILTER_ELEMENTS_BY_CATEGORY` version 8, `FILTER_ELEMENTS_IN_ROOM` version 4, `FIND_CLASHES` version 5, `FIND_DUPLICATE_ELEMENTS` version 4, `FIND_LIBRARY_FAMILIES` version 2, `FIND_VIEWS_SHOWING_ELEMENT` version 2, `LIST_GRIDS` version 5, `LIST_LINKED_MODELS` version 4, `MEASURE_CEILING_HEIGHT` version 4, `MEASURE_PERIMETER` version 2, `ORDER_ELEMENTS_BY_POSITION` version 2, `PLACE_ADAPTIVE_COMPONENTS` version 2, `READ_CEILING_GRID` version 2, `READ_MODEL_WARNINGS` version 3, `REPORT_FAMILY_FORMS` version 9, `REPORT_WALL_JOIN_TYPE` version 2, `SELECT_BY_PARAMETER_VALUE` version 6, `SELECT_BY_WORKSET` version 2, `SELECT_IN_REGION` version 3.

**Merged earlier in the same round:** `ADD_DATUM_LEADERS` version 2, `ADD_ELECTRICAL_DISTRIBUTION` version 3, `ADD_LOAD_CLASSIFICATION` version 2, `ATTACH_WALLS` version 2, `AUDIT_MEP_OPENINGS` version 3, `CHANGE_ELEMENT_TYPE` version 4, `CHECK_FLOW_DIRECTION` version 2, `COPE_FRAMING` version 2, `CREATE_ASSEMBLY_VIEWS` version 2, `CREATE_DRAFTING_VIEW` version 2, `CREATE_FAMILY_FREEFORM_SOLID` version 3, `CREATE_FROM_ROOM_BOUNDARIES` version 4, `CREATE_HVAC_ZONE` version 4, `CREATE_MEP_SYSTEM_TYPE` version 3, `CREATE_PLAN_VIEW` version 3, `CREATE_ROOM_ELEVATIONS` version 4, `CREATE_TOPOSOLID` version 2, `CREATE_WALL` version 4, `CREATE_WALL_ELEVATION` version 2, `CREATE_WIRES` version 2, `DELETE_ELEMENTS` version 9, `DIMENSION_ROOMS` version 2, `DIMENSION_VIEWS_BY_RULES` version 2, `DISALLOW_JOIN` version 2, `DISCONNECT_CONNECTORS` version 2, `DUPLICATE_VIEWS` version 4, `EDIT_CURTAIN_GRID_SEGMENTS` version 2, `EDIT_RAILING` version 3, `EXPORT_VIEWS_TO_FBX` version 2, `FIND_OVERLAPPING_LINES` version 2, `FLIP_ELEMENTS` version 5, `FRAME_ELEMENTS_IN_CAMERA` version 9, `HIGHLIGHT_VS_REST` version 2, `IMPORT_IMAGE` version 2, `LIST_REVISION_CLOUDS` version 2, `MERGE_PARTS` version 2, `MIRROR_ELEMENTS` version 3, `MOVE_TO_RAY_HIT` version 2, `OFFSET_PART_FACES` version 2, `PAINT_FACES` version 2, `PLACE_HOSTED_FAMILY` version 6, `PLACE_LINE_BASED_FAMILY` version 2, `PLACE_PATH_REINFORCEMENT` version 2, `READ_MEP_SYSTEM` version 2, `REFIT_ROOM_ELEVATIONS` version 3, `REMOVE_SCHEDULE_FIELDS` version 2, `REPORT_CONNECTOR_LOADS` version 2, `REPORT_CONSTRAINTS` version 4, `REPORT_DUCT_WEIGHT` version 2, `REPORT_ENERGY_SETTINGS` version 2, `REPORT_FAMILY_TABLES_IN_PROJECT` version 3, `REPORT_FAMILY_TYPE_CATALOG` version 3, `REPORT_FILTERABLE_PARAMETERS` version 2, `REPORT_MATERIAL_TAKEOFF` version 5, `REPORT_MEP_PRESSURE_DROP` version 4, `REPORT_MODEL_DASHBOARD` version 6, `REPORT_PIPE_SCHEDULES` version 2, `REPORT_ROOM_LIMITS` version 2, `REPORT_SPRINKLER_LAYOUT_SPACES` version 2, `REPORT_SPRINKLER_NETWORK` version 4, `REPORT_VIEW_REFERENCES` version 2, `REPORT_VIEW_TEMPLATE_CONTROL` version 2, `RESET_VIEW_GRAPHICS` version 2, `SET_CATEGORY_VISIBILITY` version 2, `SET_CROP_BOX_SETTINGS` version 2, `SET_ELEMENT_LEVEL` version 5, `SET_ELEMENT_PHASE` version 2, `SET_MEP_SLOPE` version 2, `SET_PARAMETER_VALUES_BY_ID` version 12, `SET_RAILING_TYPE` version 5, `SET_ROOM_LIMITS` version 2, `SET_SCHEDULE_FILTERS` version 3, `SNAP_TO_GRID` version 2, `UPDATE_SAVED_SET` version 3.

**The add-in's own reads whose signed proofs are stale:** all of them on 2026-12-27. All but `HERON-REVIT-SYS-030` were stale
before pull request [#2286](https://github.com/Ajmalpshaik/Heron-AI/pull/2286), which gave every reply its model's path and
made that one stale too. `python tools/prove-agent.py check` names them and says why;
the older ones are [row 5b-2345](../fragment-issues/row-5b-2345.md). Each is proved and signed again by the owner.

### Run on Revit 2024, 2026-12-27, later the same day

Cards from main `dba1e2284`, on a new scratch model that was not saved as proof of anything; not workshared. Run by the session that had Revit open and
reported to the one that wrote this page, which had none. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UC77 | **PASS**, the sixth: Create Floor with no height made a slab on its level; a NaN that is typed is still refused. The other five passed earlier the same day, above | - |

Nothing here signs or promotes anything.

### Later run on Revit 2024, 2026-12-27 (third batch)

Main `7e257f02e` or `71e31e6d1`, a scratch project, by hand through Heron. No proof: nothing is signed or
promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UC13 | **Part, PASS**, on `7e257f02e`. Six transfer tools between two scratch projects: 2 view filters copied and a second run said all 4 were already here; line styles and *Hidden* left as they were and said; object styles for Walls, made different first, copied and read back (projection 7 to 2, cut 9 to 5, material); schedules and templates copied; an unknown source project REFUSED naming the open ones; no match REFUSED | material clash with contents, shared parameters - NOT RUN |
| UC13 | **FAIL** on `7e257f02e`, drafting views and legends: each arrives twice, and for the drafting view the one the reply names is empty while the other holds the lines. A repair is running on `session/VIEWX-20261227`, which writes the row and the issue | the repair, then this again |
| UC57 | **Part, PASS.** Mark contains *1* on doors: 15 found. *exactly*, a blank name and Family with *gt* were REFUSED with nothing scanned. One region: exact 1.1 s, by box 0.3 s, the same 12 | a workset, a turned link |
| UC67 | **Part.** Timed: 8,002 detail lines deleted with `expectedCount` in 27.6 s; 5,000 without it in 10.7 s (3.4 and 2.1 ms each). Later: 13,016 lines through a category filter stopped at 50 s and rolled back whole, the model as before, and said so; deleting the view holding 13,027 elements took 3.9 s. **Stays open** ([issue #2145](https://github.com/Ajmalpshaik/Heron-AI/issues/2145)) | the view-filter report and the tall picture; the same count both ways |
| UC70 | **PASS**, dry. *delete all the walls in the model* with 3 ducts selected: nothing was sent, and the tool was only offered with what it needs | - |

### Later run on Revit 2024, 2026-12-27 (fourth batch)

A scratch project, by hand through Heron, each row on the commit it names. No proof: nothing is signed or
promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UC28 | **FAIL** on `71e31e6d1`, on one part: a free railing asked to *reset to its host* was KEPT; everything else in the row passed. Another session repairs it (`EDIT_RAILING` version 4), passes on `708039752` and records its own rows | this row on the repair |
| UC39 | **FAIL** on `71e31e6d1`: a desk that cannot leave its level was counted as snapped and did not move. Another session repairs it (`MOVE_TO_RAY_HIT` version 3), passes on `708039752` and records its own rows. A diffuser that can move, same build: up to 2600, then again NOTHING CHANGED; +50 twice gave 2650 then 2704 (it meets the ceiling's upper face at 2654), a third time NOTHING CHANGED; down again 2654 | the ceiling in a link, the one-face ceiling |
| UC40 | **Part, PASS.** Slope, `71e31e6d1`: end left empty, the lower end held, 1.00% read back; *downstream*, 0 and -100 refused. Wires, `831bc8597`: straight and arc drawn, 2 of 2 ends on a device; *wavy* refused. Routing, `831bc8597`: junction Tee already so, Tap set, *dance* refused with the list | a chamfer wire |
| UC41 | **Part, PASS**, `71e31e6d1`. A system type with an abbreviation in use was made with the warning, the same name refused; voltage types 7 to 8, again nothing added; load classifications 32 to 33, again nothing. Zone: a space only in Default was not called moved, one from another zone was named as LEFT, the same name refused | the zone on Revit 2027 |
| UC43 | **Part, PASS**, `71e31e6d1`. Room elevations with 0 views refused; the camera name *Bad: name* refused (its words hold a literal `\r\n`), a good one made; an image into 3D refused, into a drafting view placed | the assembly half |
| UC45 | **Part**, `831bc8597`. Furniture as the run category, an unknown category and two rules for Ducts were refused; three plans by two rules answered 0 runs, no ducts seen in them | the dimensions themselves - NOT RUN |
| UC47 | **Part, PASS**, `71e31e6d1`. A template's overrides, filters, unknown names refused, opposite-drawn lines found and 2-degree ones not, a missing FBX folder refused and a good file written | revision clouds (the model had none), `REFIT_ROOM_ELEVATIONS` |
| UC55 | **Part, PASS** (commit not named): an unknown category was said | version 7's counts, one with a link |
| UC60 | **Part, PASS**, `71e31e6d1`. Grids with and without links, a missing and a denied folder said, a slab's perimeter 20000, lines said not measurable. `READ_CEILING_GRID` read 600 x 600, and a ceiling with no grid was said (commit not named; a wall there is called *this ceiling*, being repaired in another session) | circle and holes, wall joins, views showing an element, library families |
| UC63 | **PASS**, `831bc8597`. Chat A drew 9,000 lines (11 s); chat B's read and change were refused in 0.3 s, *in use by another chat ... at the latest in about 3 minutes*, NOT RUN | - |
| UC71 | **PASS**, `831bc8597`. An area boundary drawn twice in one plan, and in Gross Building and Rentable: both times all 8 were in `notCompared`, *Revit does not say of which area scheme*, and nothing was handed on | - |
| UC72 | **PASS**, `831bc8597`. 2,102 diffusers, 1,050 pairs, 1.5 s: 550 extras NOT LOOKED AT, the limit of 1,000 said, the oldest kept; two tagged younger ones were kept, not handed on. The reply was 266,412 characters; another session records that as its own row (its item 9) | - |

### Later run on Revit 2024, 2026-12-27 (fifth batch)

Main `831bc8597` unless a row names another head, a scratch project, by hand through Heron. No proof:
nothing is signed or promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UC25 | **PASS.** Nothing asked was refused; a diffuser and a desk *cannot flip its work plane*; a face-based receptacle was flipped and read back | - |
| UC30 | **FAIL** on one part: `REPLACE_MATERIAL` loses a wall's core boundaries; another session repairs it and records its own row (its item 13). Passed: a room named twice gave one floor, *777* was refused by name, a curtain line 2003 beside 2000 was skipped, a segment was removed, again refused, and restored, 2 layers of one material were changed and again NOTHING CHANGED, path reinforcement refused on a non-structural slab and made on a structural one. A second floor by a second call: [row 5b-2461](../fragment-issues/row-5b-2461.md) | the property line needs Revit 2027 (on main a compile error there; one plain sentence on `784d114c9`) |
| UC36 | **Part, PASS.** The rooms used were said, name and number targets optional, an element in no room named and not written | the values against version 4 |
| UC42 | **Part.** The flow check and the system read ran with 0 findings and no abbreviation; the openings audit was refused for want of `openings` | two wrong joints, an abbreviation, the openings audit - NOT RUN |
| UC43 | **Part, PASS**, the assembly: a good assembly's views were made with a part list. Two identical assemblies share one type and name, as Revit does | the unfinished assembly |
| UC45 | **PASS.** Three plans in one call by two rules: 9 runs, 9 dimensions; again 0, *already dimensioned in this view to a wall*. The rule that matches nothing is in the fourth batch | - |
| UC52 | **FAIL** on one part: a solid that vanished in trial 4 was not said; another session repairs it and records its own row (its item 14). Passed: tiny half-circle arcs drawn in an extrusion, blend and sweep path, a 0.63 mm arc refused by name, locks 2 new, then 1 new and 2 already, then NOTHING CHANGED, a plane with no face refused, 5 flex trials with the values back | the region arc (no region type in the family), the nested part |
| UC59 | **Part.** `FIND_CLASHES` on a pipe clear of the new wall said *through nothing*; `COMPARE_ELEMENTS` on nine ran | a clashing pipe, the overlapping wall pairs, the Navisworks file, one ceiling over three rooms |
| UC62 | **Part.** Groups: 7 types and 2 assemblies listed | workshared, unused types, phases |

### Later run on Revit 2024, 2026-12-27 (sixth batch)

Main `831bc8597`, a scratch project or a scratch copy of a Revit sample. No proof: nothing is signed or
promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UC23 | **Part.** `place-adaptive-components` v2: two groups gave two instances, read back; a group of 2 for 3 points was named. **Three points in one place were placed**, and a call that placed 0 was KEPT with 2 modified - both passed to another session | a group Revit will not take |
| UC31 | **Part**, the `PLACE_LINE_BASED_FAMILY` part only: a beam was placed. A line based Generic Model cannot be placed by any tool, and a wrong type was KEPT with 1 modified: **FAIL**, passed to another session | the other ten tools |
| UC42 | **Part, PASS**, the openings audit: 8 pipes in one opening counted 8, six named *and 2 more*; an empty opening was reported STALE | two wrong joints |
| UC59 | **Part, PASS.** Eight pipes through one wall were each found with the wall named; two overlapping wall pairs read as one line twice, then two lines each with its own pair's ids; one ceiling over three rooms gave each room its own height and coverage, and a room whose limit was under it read NO CEILING MEASURED with the reason | the Navisworks file, an in-place ceiling, a link on 2024 |
| UC61 | **Part.** Passed: pipe schedules (20, and the segments using them), connector loads in L/s and Pa (an unconnected duct said empty), duct weight with a flex duct listed and not weighed (the weights carry no unit), filterable parameters, view template control on views without one, a type catalogue in a project refused, the bounding box of 1,053 of 1,053 ducts. **FAIL:** the pressure drop read internal units and listed all 32 systems for a name that matched none - repaired in pull request #2402 | the pressure drop on the repair; room limits, view references, energy settings, constraints, material takeoff, family tables, global parameters, sprinkler and space reports |

### Later run on Revit 2024, 2026-12-27 (seventh batch)

Main `3d712269f`, a scratch project. Nothing is
signed or promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UC56 | **FAIL** on one case: a room that is placed and **not enclosed** reported everything outside with no reason. Passed to another session, which repairs it in pull request #2445 | that case on the repair; a room that is not placed at all - NOT RUN, it needs a hand |

Also seen: a room is named only as Revit shows it, *Name Number* (*Room 711*). Its number alone and its element
id are refused, where a view takes its id.

### Later run on Revit 2024, 2026-12-28 (ninth batch)

Cards as on main `f8e4d65a5`, scratch models made for the test. Nothing is
signed or promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UC3 | **Part, PASS.** Crossing pipes, a short pipe on a long one's middle, 40 on 50 and a desk turned 45 degrees: none listed, each pair named with what differs; a tolerance of 600 refused | rings, title blocks, spaces, phases |
| UC27 | **Part, PASS.** A wall and a floor mirrored in place: 1 mirrored, the floor in `notChecked`; two equal points: nothing mirrored, and said (outcome NOTHING CHANGED). `ATTACH_WALLS` needs Revit 2025 or later: not run | a curtain panel to a wall type; `ATTACH_WALLS` on 2025 or later |
| UC38 | **Part, PASS.** The branch alone with `withinSelectionOnly` true: 0 broken; a wall: `nothingToDisconnect`; a pipe and its elbow: 1 broken | a main with three taps; fabrication parts |
| UC59 | **Part.** A pipe through a wall: 1 found | the Navisworks file, an in-place ceiling, a link on 2024 |

### Later run on Revit 2024, 2026-12-28 (tenth batch)

Main `da5dcaaa2`, scratch models made for the tests. Nothing is signed or
promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UC11 | **PASS**, on a copy of a Revit 2020 sample family: unchanged reads *NOT SAVED*, the file is still 2020 and the window is left open; a read-only file refused in Revit's words; a changed one saved and closed. Seen beside it: the first finding of the unchanged case says Heron closes its window ([row 5b-2547](../fragment-issues/row-5b-2547.md)) | - |
| UC34 | **Part, PASS.** A column with a filter is kept, *still used by a filter rule*, and goes with its rule under `removeDependentRules`; a field that is not there is said (refusals read NOTHING CHANGED, [issue #2325](https://github.com/Ajmalpshaik/Heron-AI/issues/2325)). Room limits: +2500 set; -500, top below floor, left alone and still 2500 | the two schedule tools (a schedule on two sheets) |
| UC47 | **PASS**, complete: `REFIT_ROOM_ELEVATIONS` made 4 elevations fit, crop the room plus 100, far clip 3000 and 2000 read back; *Floor Plan: X* and *FloorPlan: X* list the same cloud, and an unknown name is said | - |
| UC50 | **PASS.** *OLD VALUE* names Body; a formula with a unit says nothing | - |
| UC51 | **PASS.** The `##OTHER##` column is of no kind Revit names and the formula is refused; `##NUMBER##` works; a column the table has not got is listed against its columns; a bad header imports nothing | - |
| UC69 | **Part, PASS** on this PC: 4 releases named, each with the same add-in code | an add-in that is older or newer |

### Later run on Revit 2024, 2026-12-27 and 28 (eleventh batch)

Main `e45a55ae7`, scratch models and copies of Revit's own samples. Nothing is
signed or promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UC4 | **Part, PASS.** One of two alike walls in an assembly is not handed on, named with the assembly; with a tag on both, the extra is named first; 4 room tags are in `notCompared`, with no extra | a stacked wall; a nested family |
| UC24 | **PASS**, complete: a floor from Level 1 to Level 2, offset -3600, the same box, and a section picture shows it; a tag is refused with its reason | - |
| UC27 | **Part, PASS.** A curtain panel to a wall type: kept, *Revit REPLACED 1 of them with a new element*, both ids named | `ATTACH_WALLS` on 2025 or later |
| UC31 | **PASS**, complete (`CREATE_WALL`'s good run has been made many times): the ten other tools each had a good run and, where the row asks, a refusal with a reason. **Two findings,** to be repaired on `session/FIX8-20261228`: `COPE_FRAMING` given a girder and a secondary beam notches the girder by the beam as well, and does not name a beam that meets nothing; `SET_ELEMENT_PHASE` on a tag says Revit gave no reason, where a tag has no phase | - |
| UC32 | **PASS**, complete: a text Revit changes as it stores it reads back *not* as written; the keyed rows read `applied` true with `readBack` filled | - |
| UC37 | **Part, PASS.** Wall heights from a CSV and from rows, one a storefront with a grid line placed by hand above the new height: rolled back whole, all four walls unchanged, the wall and its row named. The gap report has it under refusals | a locked dimension, which no tool makes in a project; an element that belongs to none of the walls given |
| UC38 | **Part, PASS.** The main alone with three taps: 3 joints broken, the fittings kept; again, *joined to nothing* | fabrication parts |
| UC39 | **Part, PASS** (version 3): a ceiling with one face, a diffuser up to 2600 and one down to 2600; a second and third time NOTHING CHANGED, and said why | the ceiling in a link |
| UC46 | **FAIL** on a drafting view: `SET_CROP_BOX_SETTINGS` keeps a crop turned on in a view that has none to turn off by hand; to be repaired on `session/FIX8-20261228`. PASS: `SET_CATEGORY_VISIBILITY`; the crop box elsewhere, with a schedule and a sheet refused; `SET_VIEW_WORKSET_VISIBILITY` refuses a model that is not workshared, and *hidden* with `hideAllOthers`; `RESET_VIEW_GRAPHICS` names the filters and element overrides left | the drafting view on the repair; a sub-category override; a workset in a workshared model |
| UC58 | **Part, PASS.** The dashboard says *Not in those numbers: 16 element(s)* and lists Rooms and Curtain Panels; the category filter counts them too | the Flex Ducts figure beside the dashboard's own |
| UC59 | **Part, PASS.** A link model on 2024: `coordinationModels` reads *NOT READ* | the Navisworks file; an in-place ceiling |
| UC61 | **Part, PASS**, against Revit's own figures: room limits, material takeoff, and the pressure drop on the repair (33.192 Pa and 147.373 L/s); a system name that matches none says so. Energy settings, family tables by name and the space envelope answered; with no global parameter, constraint or fire system, each says so. **Finding,** to be repaired on `session/FIX8-20261228`: `REPORT_SPRINKLER_LAYOUT_SPACES` given a typed element id says the model has no such space | view references; global parameters, constraints and a sprinkler network where the model has them |

### Run on Revit 2024, 2026-12-28, the night run

Main `a633f7717`, scratch models and Revit's own samples. Nothing is signed or
promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UC28 | **PASS**, complete, on `EDIT_RAILING` version 4: a free railing *cannot be reset - it has no host* and nothing of it changed; of two, only the hosted one took the reset and the new type, 900 to 1100; a wrong host with a flip changed nothing. The refusals read NOTHING CHANGED ([issue #2325](https://github.com/Ajmalpshaik/Heron-AI/issues/2325)) | - |
| UC29 | **Part, PASS**, with levels measured from the Survey Point: the toposolid's top at the level, a type nobody has refused; the marker 1000 mm in front, facing the wall, which shows in the view; a toposolid given for a wall refused | the marker on Revit 2020 |
| UC34 | **PASS**, complete: a schedule on three sheets, its three sheet copies handed to `SET_SCHEDULE_FILTERS`: one rule added; `SET_SCHEDULE_SORT_GROUP` one line, and a column that is not there refused. Beside it, FIX9 has both: a filter rule on a Type column or a number is refused in Revit's words, and the same rule added again is kept twice with no word. Repaired since: `SET_SCHEDULE_FILTERS` version 5 ([row 5b-2590](../fragment-issues/row-5b-2590.md)) | - |
| UC35 | **Part, PASS.** `UPDATE_SAVED_SET`: made with 1, replaced with 3, one removed, an unknown set refused. One element given twice cannot be asked with typed ids | a set borrowed by another user |
| UC40 | **PASS**, complete: the chamfer wire is what the card calls *straight*, and it was drawn in the earlier run | - |
| UC49 | **FAIL** in a family: a small part asked by id comes out at the edge, cut, with connector symbols filling the picture; what the reply says is hidden stays drawn. Without the connectors it frames well. PASS: a made-up id is skipped and named, and only made-up ids are refused. Repaired in code since, not tested in Revit ([row 5b-2610](../fragment-issues/row-5b-2610.md)) | small parts in a family, on the repair |
| UC60 | **PASS**, complete: a round floor's perimeter; a square with a round and a square hole, the holes said as not added; views showing an element; library families looked through; two walls, one straight and one an arc, meeting at both ends: 2 corners, Butt | - |
| UC62 | **Part, PASS.** Groups (10 types, 3 assemblies, one holding a door set), phases, and families with unused types answered | a workshared model |

### Run on Revit 2024, 2026-12-28, thirteenth batch

Scratch models and copies of Revit's own samples. Each row names its commit. Nothing is signed
or promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UC39 | **PASS**, the rest: a ceiling in a **link** (main `a633f7717`, a ventilation sample). A free grille from below, up: it stands under the linked ceiling (top at 2353 mm), and again NOTHING CHANGED; down: to the linked floor, -1067; up again the same, 2299 | - |
| UC57 | **Part, PASS** (commit not named): Mark contains *1* on doors, 22 found. *exactly*, a blank name and Family with *gt* REFUSED with *NOTHING was scanned*. Select In Region: touching 2, exact 2, a cut region 1; 0.5 to 0.6 s each | by workset, the model is not workshared; a turned link |

### Run on Revit 2024, 2026-12-28, fourteenth batch

Scratch models and copies of Revit's own samples. Each row names its commit. Nothing is signed
or promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UC4 | **Part, PASS** (main, commit not named): a true copy of a wall, one of the two with two doors, is not called a duplicate and is named as a pair that differs in its inserts; group copies and stacked wall members are named as *part of* and not handed on; groups are named as not compared; of a true pair with a tag on the newer, the tagged one is kept | a nested family |
| UC33 | **Part, PASS** (commit not named): a level handed in once more, dry: rolled back, `refused` empty | that the level is named once in the answer |
| UC34 | **PASS** again (at `42e758711`): a schedule on two sheets handed as both its places: one rule added, sorted once, one column gone; a column with a filter refused and kept; with `removeDependentRules` both gone; a column it has not, refused; a room below its own floor left as it was | - |
| UC39 | **PASS**, the last case (commit not named): in a view with ceilings hidden nothing moved, `noHit` 1 | - |
| UC48 | **Part, PASS** (main `60ce409fc`, a copy of the HVAC sample over its linked architect's model): a box of the plan draws the linked walls, cut at the box's edges, and names 4 grids; an id that does not exist REFUSED | a family's Front view |
| UC60 | **PASS** again (commit not named): `MEASURE_PERIMETER` on a floor with a hole 8000 with `holesSkipped` 1; three walls closing a triangle give three corners and 0 free ends; elements ordered by position; library families found; views showing an element right, though told in ids | - |
| UC61 | **Part, PASS** (commit not named): view references on a wall, material takeoff (a floor less its hole, 3.5 m2; *level* said not to be a way to group), energy settings, the space envelope and global parameters answered | global parameters, constraints and a sprinkler network where the model has them |
| UC62 | **Part, PASS** (commit not named): `REPORT_PHASES`, `SELECT_BY_PHASE` (307 walls; an unknown phase names the two there are, but reads ANSWERED) and `READ_ELEMENT_PHASE`. The phase reply reading ANSWERED is being repaired (FIX24) | a workshared model |
| UC67 | **Part** (main `60ce409fc`, a copy of the HVAC sample with 6 links, 10,010 elements, 37 views, 13 filters). `REPORT_VIEW_FILTERS` version 10 on every view: 16.8 s, then 10.2 s; with `detail=brief` 0.7 s, and 0.7 s for the call of [issue #2195](https://github.com/Ajmalpshaik/Heron-AI/issues/2195). A picture of a plan over a linked building: 0.3 s at 320 px, 0.4 at 1000 and 1600, 0.7 at 2400, a region 1.1 s: the 5 to 15 s of [issue #2196](https://github.com/Ajmalpshaik/Heron-AI/issues/2196) are not reproduced | the tall picture of #2196 on a large model; the same count both ways |
| UC77 | **PASS** again, Create Floor (commit not named): no height KEPT; 2700 REFUSED, *Leave the height out*; a typed NaN REFUSED, *not a real number* | - |

### Run on Revit 2024, 2026-12-28, fifteenth batch

Scratch models and copies of Revit's own samples. Each row names its commit. Nothing is signed
or promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UC36 | **Part, PASS** (main `f1b95dd09`): an air terminal and a wall are written with their level; an area reinforcement with no level is named and left | an element with no position; the values against version 4 |
| UC55 | **PASS**, complete (main, commit not named, a copy of the HVAC sample): walls with links, 0 here and 1128 in the one loaded link, said not to be selected; host only 0; a category that is none REFUSED | - |
| UC57 | **PASS**, complete (main, commit not named): contains answered; *exactly*, a blank name and Family with *gt* REFUSED with nothing scanned; a region over the link 93, and 87 exact; with the link turned 90 the turned region gives 93 and 87 again and the old place 45; turned back, 87; 0.4 to 1.4 s each. Workset in a model without worksets: refused in the right words, though the reply reads ANSWERED. Also seen: `REPORT_LOCATION` says a Revit link has *no position and no bounding box*, and `ROTATE_ELEMENTS` that one it did turn *could not be checked*. The workset reply, `REPORT_LOCATION` and `ROTATE_ELEMENTS` on a link are being repaired (FIX24) | - |
