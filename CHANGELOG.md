# Changelog

What changed in each release of Heron AI, newest first, in plain words. Each release's page on
[GitHub Releases](https://github.com/Ajmalpshaik/Heron-AI/releases) carries the files, their SHA-256
checksums, and exactly what was run before it was published. Versions are `major.minor.patch`; while
Heron is `0.x`, a minor step can change how things work.

**The counts below are what each tag held**, frozen with it. Any one can be checked with
`git grep -h '^heron-status:' <tag> -- 'brain/fragments/*/fragment.yaml' | sort | uniq -c`; what holds
today is the same command on `main`, and the [Revit tool catalogue](docs/guide/revit-tool-catalogue.md).

---

## Not released yet

**What waits for the next release from the overnight check of 2026-12-21 and 2026-12-22.** It is not every
change since v0.5.0: `git log --first-parent v0.5.0..` lists the rest. The work was done in cloud sessions
with no Revit, so **nothing below has been run in Revit**; the runs owed are Groups
[TT](docs/needs-checking/group-tt.md) to [UA](docs/needs-checking/group-ua.md). A tool whose code changed is
DRAFT again until it is proved again; it still runs in a chat, saying DRAFT
([D-249](docs/decisions/D-249.md)). What was found and not repaired is in rows 5b-2328 to 5b-2352, each with
its issue.

### Bars in the slab, arms that fall to the drain, and answers that name what they found, 28 December 2026 (partly run on Revit 2024)

The checks owed are [Group WA](docs/needs-checking/group-wa.md). Each tool named here is DRAFT and says so when it runs.

- **Read Element Parameters** and six other tools read *Category* again: a name two of Revit's own parameters share is one value when both
  read the same (row 5b-3130).
- **Place Path Reinforcement** lays the bars to the side the slab is on, and refuses a line that is off the slab or that carries the same
  bars already, with nothing made (row 5b-3131).
- **Set MEP Slope** holds the end of a level arm that stands on its drain, and names it. **Connect Air Terminals** takes a fall, *1%* or
  *1:100*, and draws the arms of a drain to it; it counts sprinklers and fixtures by themselves (rows 5b-3132, 5b-3133).
- **Create Curtain System** and **Create Mass Floors** refuse the type of a mass (row 5b-3134).
- **Dimension Element Faces** keeps *outside* outside where a partition meets the wall, draws no size twice, and says when a wall is measured
  to its own end. **Dimension Rooms** keeps a string off the next room (rows 5b-3135, 5b-3136).
- **Apply View Filter** runs with *solidFill*, *enabled* and *keepOtherSettings* left out (row 5b-3137).
- **Trace Connectivity** names each pair of ends that touch and are not joined, with the point. **Read Room Geometry** gives the corners in
  millimetres. **Describe Elements** names a type. **Place Fabric Reinforcement** says why no slab took it (rows 5b-3139 to 5b-3142).
- **Change Element Type** names beforehand the joined ends where Revit will put a transition (row 5b-3143).
- **A sheet's DWG has a new name.** It was *name.dwg*, "Plans.dwg", and is *number - name.dwg* now, "A101 - Plans.dwg", as its PDF is. A drawing
  that links to the old name will not find the new file. *fileNaming=name* gives the old names. **Export Views To DWG**, **Export Sheets To
  PDF** and **Export Views To CAD Format** take *fileNaming*: *number - name*, *name - number*, *name* or *number*; Heron asks once before an
  export of sheets, and the answer shows one file name (row 5b-3144).
- **Export Views To DWG** refuses an unknown export setup with the ones there are. Nine job methods are put right (row 5b-3144).
- **Select Types** lists text, dimension and filled region types. **Edit Text Values** says when no note holds the words. **Create Section
  View** can cut along a run (rows 5b-3146 to 5b-3148).

### One wall that will not take its top, a duct with no face, and names that are said, 28 December 2026 (partly run on Revit 2024)

What ran on Revit 2024, and what is owed, is in [Group VY](docs/needs-checking/group-vy.md). Each tool named here is DRAFT and says so when it runs.

- **Shape Wall Tops To Roof** keeps the walls Revit takes when it will not take one of them, and names that one with Revit's words. A wall held by
  its corners is told which walls hold it and how to let go. A ridge is drawn as one point (row 5b-3090).
- **Report Curtain Elements** no longer counts a cell joined to its neighbour as a panel (row 5b-3091).
- **Set Curtain Wall Embed** no longer says *no wall now* of an opening Revit has still to make, and says that turning it off closes no opening
  (row 5b-3092).
- **Slope Roof Edges** gives the two calls that make a gable on a square roof (row 5b-3093).
- **Duplicate Views** refuses a copy of no view (row 5b-3094). **Arrange Tags** tells tags on each other from tags that are only near, and says how many
  moved (row 5b-3095).
- **Create Linear Dimension** says why there is no face: a duct or pipe drawn as one line at this detail level, or a family with no solid (rows 5b-3096,
  5b-3097).
- **Fit MEP Joints** says in millimetres when a branch stands beside its main, and which *toleranceMm* cures a short stub (row 5b-3098).
- A **fitting family just loaded** can be used at once. Revit refuses a fitting of a family that was never placed, with no reason, so **Fit MEP Joints**,
  **Offset MEP Section**, **Draw MEP From CAD**, **Create Parallel Runs**, **Create MEP Runs** and **Set Routing Preference** switch it on first and say so (row 5b-3099).
- **Check Sleeve Size** reads the placed sleeve before its type, and takes the sleeves a find left (rows 5b-2978, 5b-2464).
- **Set Object Style**, **Transfer Line Styles Between Documents**, **Set Graphic Display Options** and **Apply Visual Preset** know a line style by the name
  the modeller sees (row 5b-2993).
- **Create Plan View**, **Create Drafting View**, **Create 3D View** and **Create Room Elevations** say the name of the view they made (row 5b-2708). A
  3D view name that is taken is refused before one is made (row 5b-2652).
- **Copy Parameter Value** does not copy an area into a length (row 5b-2654). **Check Family Standards** checks the two ends of a valve that has side
  ports (row 5b-2632).
- **Create Opening**, **Create Family Forms**, **Draw Family Detail Lines**, **Draw Family Filled Region** and **Draw Family Symbolic Lines** say that a shape's sides
  cross; they said its corners lie on one line (row 5b-2650).

### A zone needs a space, a slab level is not a storey, and a filter for a name to come, 28 December 2026 (partly run on Revit 2024)

The checks owed are [Group VX](docs/needs-checking/group-vx.md). Each tool named here is DRAFT and says so when it runs.

- **Create HVAC Zone** makes no zone when nothing given is a space, and with *addToExisting* puts the spaces in the zone of that name
  that is there (row 5b-3055).
- **Filter Elements In Room**, **Count By Spatial Container** and **Check Room MEP Completeness** no longer take a level lower than half
  the room's height for the storey above, name the level they took, and tell what stands above it (row 5b-3056).
- **Center Room Tags** counts only the tags that moved, says which stood in the middle already, and gives the reason for each one refused
  (rows 5b-3053, 5b-2410).
- **Create View Filter** and **Set View Filter Categories** make the rule again for a part of a name nothing has today, and say it catches
  nothing today. Where Revit goes by no part of a name, as on a wall's Base Constraint, the rule is refused: it could never catch
  anything (row 5b-3052).
- **Check Room MEP Completeness** counts a duct, a pipe or a tray in the room its middle is in; it passed over them without a word. The
  three room tools now find where an element stands by one rule, and name what has no place (row 5b-3085).
- **Place Accessory On Run** leaves a run in a model group whole and names the group; a cut there changes one copy of the group alone.
  **Offset MEP Section**, which refused it already, names the group too (row 5b-3054).
- **Measure Run Quantities** no longer prints the lists of words it works with (row 5b-3072).
- **Select View Templates** refuses a usage it does not know (row 5b-3051).

### A 3D view's picture that shows the building, and a room by its name or its number, 28 December 2026 (not run in Revit)

These are in the add-in, so they need Revit started again. The checks owed are [Group VZ](docs/needs-checking/group-vz.md).

- **A picture of a 3D view** shows its section box or its crop. It could come as a speck on a white page, because Revit also drew scope boxes
  standing far away. Those, and levels, grids and base points past the box, are left out of the picture and named; the view itself is not
  changed (row 5b-3110).
- **A room, space or area** is found by its name alone or its number alone. When more than one has it, each is listed with its number, its
  level and its id, and none is chosen (row 5b-3071).
- **A move with only things inside a link selected** is refused and names the link. It took everything in the view. The word *selected* says the
  same. Revit 2020 to 2022 cannot tell what is selected in a link, and there the preview says so (row 5b-2613).
- **A picture round a tag** that Revit gives no size for is taken round its head and what it tags (row 5b-2428).
- **A box that stops a job** and whose words Revit does not give is reported with what Revit posted just before it (row 5b-2363).
- **A sketch or a stair that Revit refuses** is taken back without Revit's error box opening. The box could stop a whole job with nobody at
  the PC (row 5b-3111).

### One name in Properties is one parameter, and a number that is taken is said, 28 December 2026 (partly run on Revit 2024)

What ran on Revit 2024, and what is owed, is in [Group VW](docs/needs-checking/group-vw.md). Each tool named here is DRAFT and says so when it runs.

- **A name that Properties shows once is one parameter now.** A duct's Middle Elevation, an air terminal's Flow, a column's Base Offset and a
  sheet's Sheet Number were refused as two parameters of one name, because Revit hands them out twice. Mended in fifteen tools (row 5b-3030):
  **Read Element Parameters**, **Read Element Table**, **Export Parameters To CSV**, **Copy Parameter Value**, **Select By Parameter Value**,
  **Color By Parameter**, **Edit Text Values**, **Assign Location Data**, **Compare Elements**, **Compare Models**, **Find Duplicate Values**,
  **Show Analysis Heatmap**, **Find Clashes**, **Check Model Standards** and **Renumber Sequential**.
- **A name that Properties really shows twice is still never chosen from.** The answer says how each one is named, and a tool that reads gives
  what both hold.
- **Renumber Sequential** refuses in words when a number is taken: the number, the room or sheet that has it, and the first start that is free.
  The numbers taken are read from the model when none are given (row 5b-3031).

### Metres for each size, an accessory at each point, and a demolition taken back, 28 December 2026 (partly run on Revit 2024)

Each tool named here is DRAFT and says so when it runs. What ran, and what is owed, is in [Group VV](docs/needs-checking/group-vv.md).

- **Measure Run Quantities** answers *how many metres of pipe of each size* in one call: name the parameter to group by, or two, and
  each group comes in metres or square metres with its pieces (row 5b-3015).
- **Group And Count** says the unit of its totals. They came in feet with no word of it (row 5b-3016).
- **Place Accessory On Run** takes a list of points: a damper at each wall a duct goes through, several on one duct, in one call. The
  fire damper method works that way now (row 5b-3013).
- **Set Element Phase** takes a demolition back, and says which phase comes first when two are the wrong way round. *Not demolished*
  with a phase given is refused; it demolished the element in that phase (rows 5b-3010, 5b-3011).
- **Dimension Rooms** says what it was handed when that is no room (row 5b-3012).
- **Report MEP Pressure Drop** opens with the systems that have a pressure, the highest first, and says the rest in one line (row 5b-3014).

### The whole offset, a dry run that is refused, and line styles by the name you see, 28 December 2026 (partly run on Revit 2024)

Each tool named here is DRAFT and says so when it runs. What was tested on Revit 2024, and the checks owed, are in
[Group VU](docs/needs-checking/group-vu.md).

- **Offset MEP Section** makes the whole offset in one step: four elbows, insulation and lining, up, down or to a side, on ducts,
  pipes, cable trays and conduits. Too short for its elbows, it says the shortest that works (row 5b-2990).
- **A tool sends a chat only to a next tool that takes what it left.** Offset MEP Section and the sprinkler method named a result Heron
  then refused (row 5b-2991).
- **A dry run the tool refused** reads REFUSED, no longer ROLLED BACK with how to keep it. One with nothing to change says so (row 5b-2992).
- **Remap Line Styles**, **Create Line Style**, **Draw Family Detail Lines**, **Draw Family Symbolic Lines** and **Set Family Form
  Subcategory** find a style by the name you see, with or without its brackets, capitals no matter (row 5b-2993).
- **A duct or pipe too short for its new size:** Heron says what Revit's *opposite direction* means and what to do, whichever tool
  asked (row 5b-2994).
- **List Views On Sheet** refuses a sheet number that is not in the model and names the nearest (row 5b-2995).

### A door in the middle of a wall, open ends that are named, and a level for each piece, 28 December 2026 (partly run on Revit 2024)

The checks owed are [Group VR](docs/needs-checking/group-vr.md). Each tool named here is DRAFT and says so when it runs.

- **Dimension Rooms** finds the face of a wall with a door or window in its middle, and names each size it could not make, with the wall
  and why (row 5b-2930).
- **Find Dead Ends** names an open end on a run that does serve something too, with its place and level, and counts open ends. An unwired
  electrical connector is said apart, not counted (rows 5b-2931, 5b-2634).
- **Report Connectors** no longer counts insulation or lining as a joint, and writes sizes and places in the project's units (row 5b-2932).
- **Place Hosted Family** needs only the points: room points, hinge points, sill and rotation may be left out, and the answer says what
  Revit gave (row 5b-2933).
- **Distribute Along Run** puts each piece on the run's own level, or the nearest at or below it, at the same height (row 5b-2934).
- **Tag Elements In View** says how many of the new tags print nothing or only a question mark, and of which tag type (row 5b-2935).

### View filters on a size, a level or a yes/no catch what they say, 28 December 2026 (partly run on Revit 2024)

What ran on Revit 2024, and what is owed, is in [Group VQ](docs/needs-checking/group-vq.md).

- **Create View Filter** reads a size, a number, a level, a type, a workset or a yes/no as the project shows it: *ducts wider than 600*,
  *pipes DN100 and bigger*, *one filter per duct width*. Such a filter was made before and caught nothing. A value that the parameter
  cannot hold is refused, and a filter that catches nothing today says so. A type or level name that nothing has today still makes the
  filter, for later. A type name that two families share still takes both, and the answer now names them. **Changed:** one filter per
  value on *Type* makes one for each family and type, where it made one for each type name (row 5b-2920).
- **Set View Filter Categories** does the same for a new rule on a filter that is there (row 5b-2921).
- **Report View Filters** says a size in the project's units, and a yes/no as yes or no (row 5b-2922).
- **Renumber Sequential** run twice the same way says NOTHING CHANGED the second time (row 5b-2923).

### Which way it measured, open ends told, a square crop, and a PDF for each sheet, 28 December 2026 (partly run on Revit 2024)

Each tool named here is DRAFT and says so when it runs. The checks owed are [Group VP](docs/needs-checking/group-vp.md).

- **Find Nearest Elements** says in words which way it measured, reads *surface* as the gap, and refuses a way it does not know.
  It measured centre to centre under any such word (row 5b-2910).
- **Measure MEP Velocity**, **Auto Size MEP** and **Auto Size Pipe** say first how many open ends the systems have, and on which
  elements: Revit's flow is too low while an end is open (row 5b-2911).
- **Check Minimum Clearance** no longer calls a wall bare of insulation, and puts an assumed thickness on ducts and pipes alone (row 5b-2912).
- **Set View Crop** given four corners square to the view sets a plain crop rectangle, so a picture of that view gives positions. A
  small gap it closed is told in its findings, and no longer as a refusal (rows 5b-2913, 5b-2545).
- **Export Sheets To PDF** writes a file for each sheet, *number - name*, when no file name is given. It names a sheet with no file,
  and a file it wrote over (row 5b-2914).
- **Dimension Element Faces** gives a straight duct's or tray's width in a plan with no direction named (row 5b-2915).

### The ceiling under a valve, what a 3D view hides, and the level of a valve, 28 December 2026 (partly run on Revit 2024)

Each tool named here is DRAFT and says so when it runs. The checks owed are [Group VO](docs/needs-checking/group-vo.md).

- **Check Valve Accessibility** looks for the ceiling below the valve. It looked above, so a valve over a ceiling was missed (row 5b-2900).
  A valve with no level is measured from the nearest one at or below it, and that is said (row 5b-2901).
- **Check Ceiling Coordination** needs no 3D view, and says when a device stands above its ceiling. A diffuser in its ceiling could
  read as having none (row 5b-2902).
- **Check Surface Fit** picks a 3D view that shows what stands under the units, and says NOT SURE when none does (row 5b-2903).
- **Place Family On Face** places nothing behind a ceiling, floor, roof or wall that the view hides, and names it. A family for a ceiling went
  onto the roof. **Probe Around Elements** says that meeting nothing is no proof (row 5b-2904).
- **Place Accessory On Run** gives the valve or damper the level of its run, at the same height, and says which (row 5b-2905).
- **Select By Material** takes the id of one material, and refuses a name that is not there with the nearest names (row 5b-2906).

### A no that reads as a no, links that have a place, and a room's own height, 28 December 2026 (partly run on Revit 2024)

The checks owed are [Group VN](docs/needs-checking/group-vn.md). Each tool named here is DRAFT and says so when it runs.

- **Copy Routing Preferences**, **Select By Workset**, **Select By Phase**, **Extract CAD Curves**, **Place Reinforcement Symbols** and
  **Move Elements** answer REFUSED when they could do nothing and say why. A routing copy already the same changes nothing (row 5b-2880).
- **Move Elements**, asked to raise a wall, names the Base Offset to set, and says so when only the sideways part of a move was done.
- **Copy Routing Preferences** takes the source as *Family: Type* too, and says which one it used (row 5b-2880).
- **Count By Spatial Container** leaves out what is below a room's floor on the lowest level too (row 5b-2886).
- **Attach Walls**, **Paint Faces**, **Place Wall Sweeps**, **Edit Railing** and **Edit Toposolid** answer REFUSED when nothing they were
  given can be used, and name what they left (row 5b-2697).
- **Maximize Datum Extents** leaves a grid or level already at full extent alone, and says why one was not lengthened (rows 5b-2696, 5b-2509).
- **Create MEP Runs** and **Create 3D View** refuse in words where they stopped with an error or gave no reason (rows 5b-2820, 5b-2870).
- **Create Reference Planes**, given a project, names the tool that makes them there.
- **Assign Location Data**, **Count By Spatial Container**, **Filter Elements In Room** and **Check Room MEP Completeness** put a device
  above a ceiling in its room when the height the room was given reaches it (row 5b-2886).
- **Rotate Elements** checks the turn of a linked model, and **Report Location** says where one is (row 5b-2882).
- **Measure Fitting Area** measures fittings only, and names a duct or pipe instead of adding it (row 5b-2887).
- **Trim Extend Elements** warns of broken connections for ducts and pipes only, not for walls (row 5b-2881).
- **Stack Tags**, **List Views On Sheet**, **Report Family Tables In Project**, **Tag Elements In View** and **Find Duplicate Elements** no
  longer print their own working values, and Stack Tags says why a tag was not moved (rows 5b-2883, 5b-2509).
- **Bringing a model to the front** no longer ends with the line that it is not in front (row 5b-2810).

### Tees and crosses on a main that is there, falls, circuits, and names as Properties shows them, 28 December 2026 (partly run on Revit 2024)

Each tool named here is DRAFT and says so when it runs. The checks owed are [Group VS](docs/needs-checking/group-vs.md).

- **Fit MEP Joints** still taps first. Where a pipe or duct type has no takeoff it now cuts the main and builds the tee, or a cross for two branches from
  opposite sides, which it used to join to each other over the main. Cable tray and conduit get their tees too, and only a gap under 500 mm is named.
  The main's insulation goes on the new tee, and a branch that misses the main is told by how far (rows 5b-2950, 5b-2959, 5b-2960, 5b-2961).
- **Split MEP Run** splits a cable tray and a conduit, and says which piece is which and how long (rows 5b-2951, 5b-2960). A run in a group is refused, and so is a main in a
  group that *Fit MEP Joints* would have to cut: Revit would change one copy of the group and leave the others (row 5b-2964).
- **Write Element Parameters**, and the same step in **Set Parameter Values By Id** and **Import Parameter Values**, takes a distribution system, a phase and other
  references by the name Properties shows, and refuses a name that two share. *None* empties one, a blank never does (row 5b-2952). A flow of *150 L/s* that was written right is no
  longer called snapped (row 5b-2957). The *Middle Elevation* of a duct, pipe, tray or conduit, a column's *Base Offset* and others that Revit hands back twice are written
  (row 5b-2962), and when nothing at all could be written the answer is REFUSED.
- **Set Parameter Values By Id** answers REFUSED for a file or a table turned down whole, and counts a value that stood already as already so, not as written (row 5b-2963).
- **Create MEP System** gives a new circuit's real number, or says when Revit will give it (row 5b-2953).
- **Measure MEP Slope** no longer lists a right slope as too flat, says each slope and which way it falls, and runs without a minimum (row 5b-2954).
- **Set MEP Slope** takes *1%*, *1:100* or *100*, and refuses 0.01 (row 5b-2955).
- **Connect Air Terminals** hands the new pipes to the next step and not the heads, and says that arms to a drain are level (rows 5b-2956, 5b-2958).

### A hole and a sleeve are sized for the slant, and copies keep their system, 28 December 2026 (partly run on Revit 2024)

Each tool named here is DRAFT and says so when it runs. The checks owed are [Group VT](docs/needs-checking/group-vt.md).

- **Propose MEP Openings** sizes the hole for the angle a duct, pipe, tray or riser crosses at, says so when a run goes through an
  opening that is there already, and no longer names walls the run is nowhere near (row 5b-2970).
- **Audit MEP Openings** says OK only when the run fits the hole, with what is left at the smallest side (row 5b-2971).
- **Check Sleeve Size** counts the slant too, and reads a sleeve's size from its type as well as from the placed one (rows 5b-2972 and
  5b-2978).
- **Override Graphics in View** names what the view does not show now, so a look that cannot be seen is told (row 5b-2973).
- **Place Rooms** with no phase named lists the phases. A model with one phase has it taken and said (row 5b-2974).
- **Copy Elements**, **Mirror Elements** as a copy, **Create Similar** and **Copy Elements Between Documents** keep the system of a
  copied pipe or duct. Revit leaves one copied alone on *Undefined*, and several joined ones too (row 5b-2976).
- **Copy Elements**, **Mirror Elements** as a copy and **Copy Elements Between Documents** say which copies are left with open ends
  (row 5b-2975).
- **Set MEP System Type** gives a type to joined pipes or ducts that have no system. Hand in the whole joined run (row 5b-2979).
- **Reshape Flex** never takes insulation for what the flex is joined to (row 5b-2977).

### What uses a value is worked out again, and a refusal says what is known, 28 December 2026 (partly run on Revit 2024)

The checks owed are [Group VM](docs/needs-checking/group-vm.md).

- **Set Family Type Values** works out again every formula that uses what it wrote, and names each with what it gives. A size looked
  up in a size table kept the old table's size. A text naming no table the family holds is refused (row 5b-2578).
- **Group Elements** answers REFUSED for one element alone, where it said that nothing changed (row 5b-2870).
- **Set Category Visibility** names the view template as the reason only when the template holds that setting (row 5b-2871).
- **Tag Areas** and **Set Air Terminal Flow** say why an area got no tag or a terminal no flow (row 5b-2509).

### Dimensions, stacked tags, title blocks and view tools say what they do, 28 December 2026 (partly run on Revit 2024)

Each tool named here is DRAFT and says so when it runs. The checks owed are [Group VB](docs/needs-checking/group-vb.md).

- **What the view does not show takes no dimension**, and is named: between walls, grids, planes, lines, faces and families, angles,
  arcs, wall layers, runs, equipment and rooms. In a plan cropped away from the walls they were drawn there unseen.
  When the tool for faces draws nothing at all, it now says REFUSED and why (#2519).
- **Walls given to the run dimension tool** in a view that does not show them are told so, no longer that they are not parallel. In a view
  that shows them they are dimensioned centre to centre, as before. Asked for in plain words, a dimension between two walls and one
  across a room now reach the tools that draw them (#2520).
- **Stacked tags that touch or overlap are named, with the smallest gap that clears them** (`STACK_TAGS`). The gap is measured from one
  tag's head to the next, as it always was. Left out, it is now worked out from the tags (#2521).
- **A title block of another family is changed in place**, the same element, no longer deleted and placed again. A value that the new
  one has no parameter for is named (#2522).
- **A new section is named in the answer**, with its id, its scale and what it cuts across, or the reason there is none (#2523).
- **A visual preset sets silhouettes on a 3D view just made** (#2524).
- **Copying display settings from one view to others copies all of them**, not the sun alone, and says which a view's own template keeps (#2525).
- **The reinforcement read names each layer of bars once**, by the words for a wall or for a floor (#2526).

### Lists that say which ones, and reasons that are told, 28 December 2026 (partly run on Revit 2024)

The checks owed are [Group VC](docs/needs-checking/group-vc.md).

- **A reply no longer says that a list is printed under another one which holds more than it.** It prints the names, or gives their
  numbers there: *15 rooms are not enclosed* now says which 15 (row 5b-2720).
- **Create Toposurface** on Revit 2024 and later names Create Toposolid, and the other way round before 2024. It no longer says that
  the job is done by hand (row 5b-2721).
- **Set Global Parameter** says both values as the project shows them, and how many dimensions, elements and other global parameters
  follow it. With none it says that nothing moved (row 5b-2722).
- **Move Curtain Grid Line** and **Edit Curtain Grid Segments** give the id of a pinned line they refuse. **Report Curtain Elements**
  gives every line's id, its distance along the wall or above its base, and which are pinned (row 5b-2723).
- **Apply View Template**, **Create 3D View**, **Hide Elements**, **Set Pin State**, **Set Element Workset**,
  **Override Graphics In View** and **Color By Parameter** say why each element or view was left out (row 5b-2509).

### A floor's new outline keeps its dimensions, and answers that say why once, 28 December 2026 (partly run on Revit 2024)

What ran on Revit 2024, and what is owed, is in [Group VK](docs/needs-checking/group-vk.md).

- **Edit Floor Boundary** moves the edges a new outline changes, and leaves the others alone, so a dimension stays and an edge that
  follows a wall goes on following it. A floor with a dimension on it was refused by Revit. A dimension that would lose its edge is
  named before anything is changed (row 5b-2576, #2467).
- **Tag Elements In View** and **Tag Views By Rules** leave a room, space or zone hidden in the view, and name it. Revit made the
  tag and did not draw it, and it was counted (row 5b-2579, #2492).
- **Set Schedule Filters** says that *contains* is not possible on a type or level column, and names what the column holds (row
  5b-2830). **Remove Schedule Fields** counts the rules that use a column (row 5b-2831).
- **Add Datum Leaders** says that an end shows no bubble in the view, not Revit's own words for it (row 5b-2832).
- **A change that found nothing to change** says there was nothing to keep. It said to send it again once *what stopped it* is fixed
  (row 5b-2833).
- **Read Element Parameters** on more than 50 elements counts the different values and lists each element once, not three times (row
  5b-2834).
- **Displace Elements** no longer prints a table of its own (row 5b-2835).
- **A refusal that repeats** is printed with its reason every time (row 5b-2836).

### Couplers, walls by face and refusals that read as refused, 28 December 2026 (partly run on Revit 2024)

The checks owed are [Group VH](docs/needs-checking/group-vh.md).

- **Place Rebar Couplers** puts the coupler on the end you ask for and never calls one that stands missing. It refuses a coupler made
  for another bar size, and says so when the coupler family in the model has no types (rows 5b-2740 to 5b-2742).
- **Create Walls By Face** never puts a second wall on a face that carries one, and names the wall that is there (row 5b-2743).
- **Load Keynote File** refuses a file that Revit reads no keynote from and leaves the model's own keynotes as they were. When the new
  file holds fewer keynotes, it says both counts first (row 5b-2745).
- **Set View Template Control**, **Set Mass Floor Usage**, **Set Viewport Title Line**, **Set Reference Plane Length**, **Set Floor Span
  Direction**, **Place Structural Loads** and the other tools named in row 5b-2744 read REFUSED, with the reason, when they could do
  nothing. Before, they read NOTHING CHANGED or KEPT.
- **Set View Underlay** leaves a view alone that has the underlay asked for already, and says so (row 5b-2747).
- **Manage Export Setups** and four more no longer read KEPT beside a refusal (row 5b-2746).

### An error from Revit is not proof that nothing moved, and smaller answers, 28 December 2026 (partly run on Revit 2024)

The checks owed are [Group VF](docs/needs-checking/group-vf.md).

- **Moving an analytical member no longer says that nothing moved when it did.** Revit 2024 raises an error and moves the line all the
  same. *Adjust Analytical Elements* now reads each one back and says which it was (#935). *Move Elements* and *Rotate Elements* read
  an element back after an error too, and *Rotate Elements* no longer calls a member of a group pinned; *Offset Line Chain* and *Optimize Fabrication Lengths* take that one change back whole
  (row 5b-2811).
- **An opening's outline in a floor may be closed.** A last corner on the first is left out; one very near it is left out and said. Two
  points in one place in the middle are refused by number (#2457).
- **A flex duct is measured by Revit's own length.** Folded back on itself, or over the limit, is said; an end is no longer aimed at a
  flex that lies on top of it (row 5b-2816).
- **A window is no longer said to swing into the wrong room.** One whose To Room is not the one asked for is named (row 5b-2814).
- *Move to Ray Hit* refuses, and says why, when no ray met anything: in which view and how far (row 5b-2818). *Find Views Showing Element* gives the views and
  sheets by name (row 5b-2819). *Find Duplicate Elements* no longer prints its working list (row 5b-2817).
- *Place Flow Arrows* says that the arrow family has to be drawn pointing right (row 5b-2812). *Rotate View Crop* says that a callout's box
  turns with it (row 5b-2813). *Report View Filters* says which answer is the quick one (row 5b-2815).

### Exports say what they replaced, and a look is not a change, 28 December 2026 (partly run on Revit 2024)

Each tool named here is DRAFT and says so when it runs. The checks owed are [Group VD](docs/needs-checking/group-vd.md).

- **An export that writes over a file says so first**, with the time that file was last changed: parameters to CSV, a view's picture,
  FBX and Navisworks. It still writes. A CSV whose parameters are on none of the elements is refused, and no file is made (row 5b-2770).
- **Copy Tags to Replacements** no longer says of every tag that Revit refused a setting. Angle, leader and head are set one by one,
  and a pairs file that is not there reads *REFUSED*. Its list of tags that were not copied is now `notCopied`. It
  names each new element that does not stand where the old one does, because the tag is made at the old one's place (row 5b-2771).
- **A preview reads *NOTHING CHANGED*, not *KEPT*:** Draw MEP from CAD, Create Sheets, and Extract CAD Curves when it only lists
  (row 5b-2772).
- **Report Roof Reach** reads *REFUSED* when it was not given two roofs (row 5b-2773).
- **Check Model Standards** says that only `*` is a wildcard when a pattern holds other signs, such as `^` or `\d` (row 5b-2774).
- **Assign Scope Box to View** says how a scope box is taken off: leave the name empty (row 5b-2775).
- **Set Family Preview View** says when the view was the preview view already. **Another view cannot be kept yet:** Revit counts nothing
  in that change, so Heron takes it back. How such a change is treated waits for the owner (row 5b-2776).
- **List Revisions**, **Set Render Settings** and **Link Files** give Revit's own reason in three places where a sentence of .NET's
  could stand (row 5b-2777).

### A tool that refuses says *REFUSED*, 28 December 2026 (partly run on Revit 2024)

The checks owed are [Group UZ](docs/needs-checking/group-uz.md).

- **A refusal reads *REFUSED*, not *NOTHING CHANGED***, in the tools whose reason was in a text their card did not declare - stairs,
  attach, railing, fabrication, import, export, parts, document and schedule tools and more (#2512).
- **Said in words where nothing was, or only a list, before:** a wall given to *Set Datum Bubbles*, *Maximize Datum Extents*,
  *Ungroup Elements* or *Edit Slab Shape*; a CAD file that is not there; rebar where every host was passed over (#2512).

### Rebar hooks that turn into the concrete at both ends, and round columns, 28 December 2026 (partly run on Revit 2024)

The checks owed are [Group VL](docs/needs-checking/group-vl.md).

- **LOOK AT HOOKED BARS PLACED BEFORE THIS.** *Place Column Rebar*, *Place Beam Rebar* and *Place Footing Rebar* put the hook at the
  START of every hooked bar on the wrong side, so each tie, stirrup or hooked bar they placed has one hook pointing out of the
  concrete. Heron does not change bars that are already there: delete that host's rebar and place it again (#2589).
- **Both hooks now turn into the concrete,** and Heron reads each one back after it is made and says so (#2589).
- **A round column takes its bars and ties.** It was refused as *not a circle*. Each tie is one ring whose two ends meet; it is not
  lapped, and the answer says that (#2590, #935).
- **A host that Revit refuses is left as it was,** nothing of the try behind, and the other hosts are still done (#2592).
- **"Placed with no hooks, as asked" is said only when ties were placed** (#2591).

### Everyday tools say what they really did, 28 December 2026 (partly run on Revit 2024)

The checks owed are [Group UY](docs/needs-checking/group-uy.md).

- **Distribute Along Run** places the last piece when the spacing fits exactly, stands each piece at the run's height, and refuses
  several on one spot (rows 5b-2640, 5b-2641).
- **Create Shaft Opening** says which slabs the shaft cut and how much came out of each, and which only lie under or over it. A shaft
  of a few millimetres is refused as metres, and crossed corners are told as crossed (row 5b-2642).
- **Trim Extend Elements** refuses two ducts, pipes, trays or conduits that cross in plan at two heights. For walls and lines it says
  that they do not touch, and by how much (row 5b-2643).
- **Create Callout** and **Create Plan View** refuse a name already used before a view is made, and name the view that has it. A
  callout on a section works by its own width and height (row 5b-2644).
- **Set Element Material**, **Set Compound Layer Width** and **Set Object Style** name both materials when two have one name, and take
  the id of one. **Select By Material** looks for both (row 5b-2645).
- **Set Compound Layer Width** with *check only* reads *NOTHING CHANGED*, not *KEPT* (row 5b-2655).
- **Cap Open Pipe Ends** places the cap you name, refuses a type that is no pipe cap, and says which cap it placed. With none named,
  Revit picks (row 5b-2646).
- **Copy Parameter Value** says why a value was not copied, reads a value that stands on the type, and says so when nothing was
  copied (row 5b-2647).
- **Create Levels** says which level was given no name, why each one was skipped, and every height in millimetres (row 5b-2648).

### An accessory with side ports stands right or is refused, 28 December 2026 (partly run on Revit 2024)

The checks owed are [Group UX](docs/needs-checking/group-ux.md).

- **Place Accessory On Run** takes a valve or damper with side ports - trim, drain, test - by the two ends the run goes through, and names
  the side ports once as left open. On a level pipe an upright valve is refused with the pipe uncut; before, it was left with one half
  open (#2487).
- **It says plainly when a joint is two sizes**, a 65 valve on a 100 pipe, after reading both ends back (#2488).

### Schedule filters by type, level and number, and answers that say what is so, 28 December 2026 (partly run on Revit 2024)

The checks owed are [Group UV](docs/needs-checking/group-uv.md).

- **Set Schedule Filters** takes a type, a family, a level, a phase or a material by its name, a number in the column's own unit or
  the one you write, and *greater than*, *less than* and the two like them. A rule the schedule has already is not added again
  (row 5b-2590).
- **The building load run** asks once about a kind of room whose Space numbers hold letters, such as P1 and P2 (row 5b-2591).
- **Count By Spatial Container** refuses a word it does not count by, where it said that 0 were counted (row 5b-2592).
- **Replace Material** says which types have layers By Category, so that there was nothing to replace on them (row 5b-2593).
- **Save Document** says that a save was asked for; only SAVED or NOT SAVED says whether it was made (row 5b-2594).
- **Load Family** reads which Revit a family was saved in, and no longer blames a newer Revit for every family that would not load
  (row 5b-2595).
- **Set Family Form Ends** names the one type it read, where it said *the same in every type* (row 5b-2596).
- **Create Area Plan** names the tools that draw area boundaries and place areas today (row 5b-2597).
- **Select Openings** and **Draw MEP Schematic** show no code marks in their replies (row 5b-2598, #2433).
- **Update Saved Set** writes nothing, and says so, when the set holds the element already (row 5b-2599).
- *Set the airflow of all the diffusers to 200 L/s* reaches **Set Air Terminal Flow**, not a tag tool (row 5b-2600).

### Refusals that give the reason, and a roof by footprint that extends, 28 December 2026 (partly run on Revit 2024)

The checks still owed are named in [Group VJ](docs/needs-checking/group-vj.md) and [Group OY](docs/needs-checking/group-oy.md).

- **Extend Roof To Roof** extends a roof by footprint to meet another roof, every slope kept, on every release. Revit 2024 refused
  the way it used before (row 5b-1930, #1143).
- **Set Category Graphics** says which view template holds the category graphics and what to do about it, or gives Revit's own words,
  where it gave the category's name alone (row 5b-2790).
- **A colour set on a category in the host does reach a link shown By Host View.** The builders work layout and the MEP grayout said
  it never does (row 5b-2791).
- **Slope Roof Edges** gives each edge with its two ends in millimetres, and says to list the edges first (row 5b-2792).
- **Create Conceptual Form** and **Divide Family Surface** take the element number Revit shows, not only the unique id (row 5b-2793).
  A face that is already divided is said to be, with the tool that changes it (row 5b-2794).
- **Set Family Light Source** writes only what differs and says when nothing does, and gives the colour filter as red, green and blue
  (row 5b-2795).
- **Add Beam Annotations** puts spot elevations on a beam that stands alone, and on a beam that is tagged already. **Add Spot
  Elevations** and **Add Spot Coordinates** had the first of the two faults as well (rows 5b-2796 and 5b-2797).

### What was not done is told as not done, 28 December 2026 (partly run on Revit 2024)

The checks owed are [Group UU](docs/needs-checking/group-uu.md).

- **A view with no crop of its own is refused by name** - a drafting view, a legend, a schedule - by *Set Crop Box Settings* and *Set
  View Crop*. Before, the answer said it was cropped (#2460).
- **A refusal reads *REFUSED*, not *NOTHING CHANGED***, in ten tools: Create Floor, Add Datum Leaders, Offset Part Faces, Remove
  Schedule Fields, Set Schedule Filters, Create Pipe Segment, Set Routing Preference, Place Hosted Family, Disallow Join and Cope
  Framing (#2461).
- **What the view does not show takes no tag or mark**, and is named: material and multi-category tags, spot elevations, spot
  coordinates, tread numbers, area tags and span direction symbols. A selection made in another view put them there unseen (#2451).
- A tag, or anything else that has no phase of its own, is told so when given one, instead of a word of Revit's own (#2462).
- **Cope Framing no longer cuts a main beam by the beams that end on it.** Only the beam that ends is cut; the main one is named (#2464).
- The sprinkler layout read takes a Space's element id, as Revit shows it (#2463).
- **One family formula set alone works out again what uses it**, in every type, and names it, as a list of formulas did already (#2465).
- **A floor or ceiling given a new outline no longer reports Revit's own sketch dimensions as lost** (#2467).
- **Hiding a schedule column that is hidden already** is told as that, and reads *NOTHING CHANGED*, not *KEPT* (#2468).

### Pictures of family parts, a pick inside a link, and refusals that say which, 28 December 2026 (not tested in Revit)

All are in the add-in: they work once this build is installed with Revit closed. The checks owed are
[Group UW](docs/needs-checking/group-uw.md).

- **A picture of chosen parts of a family is framed on those parts again** (`revit_view_image`, with `elements` or with `around` in an
  elevation). On Revit 2024 the family's connectors and the parts round them stayed in, so a small part came out small or cut.
- **It names as hidden only what is not in the picture.** It had named three parts that were drawn. What Revit would not hide is
  named as still drawn, connectors too. A picture in a project is as it was (row 5b-2610, #2208).
- **Something picked inside a linked model is no longer called *nothing selected*.** Heron says how many are picked in which link,
  that the tool takes only this model's own elements, and what can be done. With own and linked elements picked together the tool
  runs on its own ones, and the reply says the linked ones were left out (row 5b-2612). Revit 2020 to 2022 cannot tell Heron about
  such a pick, and there the reply says so.
- **A value that is empty or wrong is named.** With two lists of points and one of them empty, the answer was *No points were given*. It
  now says which: *'toRoomAt' was given empty*. The same for numbers, lines, colours, names and every other value (row 5b-2614).
- **A revision is found by its description, its number or its date**, and not by its full name alone. *Revision 4* works too. Two that
  match are both named and nothing is chosen (row 5b-2615).
- **A name that is not found lists the names there are**: at most ten, the nearest first. For revisions, levels, types, materials,
  phases and linked models. What is chosen does not change (row 5b-2615).
- **A tool that needs a 3D view takes *ThreeD: 3D Ortho***, as Heron writes it, and the view's element id. It took the
  plain name alone. A view template is no longer taken as a 3D view (row 5b-2616).

### A heat map that runs, and an earlier tool's answer used as asked, 27 December 2026 (partly run on Revit 2024)

The checks owed are [Group UN](docs/needs-checking/group-un.md).

- **Show Analysis Heatmap** could not be run by anybody. It now colours the elements by a parameter you name, in the project's own
  unit, or by the velocity or the duct weight measured just before. It names each element it left out, and can take a heat map away
  again. A dry run of it is refused: Revit keeps the colours outside its undo (row 5b-2463).
- **A tool told to use what an earlier one found no longer runs on the selection instead.** If it cannot read what that one left,
  nothing is sent, and it says what to do (row 5b-2464).
- **Audit MEP Openings**, **Check Ceiling Coordination**, **Check Equipment Clearance**, **Check Fixture Connectivity** and
  **Check Valve Accessibility** take the elements a find left (#2372).
- **A change is refused when a value you gave would not be used** - elements typed where only a find or the selection counts, or a
  mistyped name. Before, it ran and said so after (row 5b-2465).

### Repairs after a run on Revit 2024, 27 December 2026 (partly run in Revit since)

The checks owed are [Group UK](docs/needs-checking/group-uk.md).

- **A spare or space in a panel schedule can be taken out and moved again** (`EDIT_PANEL_SCHEDULE`): Revit locks each one it
  assigns, and the tool refused every locked slot. A moved one is unlocked for the move and locked again. New: *lock* and *unlock* for the slots named, Revit 2023
  and later (#2362).
- A panel with a schedule and no Panel Name is counted in the reply, with its id (#2363).
- **A leader word the tag tool does not know is refused** (`TAG_ELEMENTS_IN_VIEW`), and *yes* now draws a straight leader; before,
  both were read as no leader (#2364).
- An energy or mechanical setting that is already so is answered *NOTHING CHANGED*, not *KEPT* (#2365).
- **A list parameter such as a wall's Cross-Section can be written again** (`WRITE_ELEMENT_PARAMETERS`): reading its choices no
  longer leaves a Revit failure behind that rolls the job back (#2375). Its reply no longer starts with a list of Revit's colour parameters.
- **A tool made for another Revit release is refused by name before anything is sent**: *ATTACH_WALLS needs Revit 2025 or later;
  this is Revit 2024*. Named directly, it was sent and came back as compile errors (#2378).
- A tool that takes its numbers from an earlier step says they cannot be typed, and which tool leaves them (#2379).
- The project browser report names a folder's parameter, and never prints its number (`REPORT_BROWSER_ORGANIZATION`) (#2380).
- **A long table in a read's reply is cut and says so**, past 100 lines and 15,000 characters; one read of 2,102 elements had filled a chat with
  266,000 characters. A table of .NET type names is not printed (#2387).
- Revit's reason for a refusal is printed without the code's own tail, *Parameter name: desiredViewId* (#2389).

### Reports and sizes that were wrong say what is so, 28 December 2026 (partly run on Revit 2024)

Each tool named here is DRAFT and says so when it runs. The checks owed are [Group VA](docs/needs-checking/group-va.md).

- **A room with no ceiling is no longer given the height of the room beside it** (`MEASURE_CEILING_HEIGHT`). It is listed as having none, with the ceiling that only
  touches its edge named; one that covers a small part and lies mostly outside is measured and marked as perhaps the neighbour's.
  Every other room with no ceiling is named in one line, where the reply had said nothing of it (#2251).
- **A routing rule set to None reads as None**, not as a family that is not loaded, and its sizes are not counted as covered (`REPORT_ROUTING_PREFERENCES`,
  `COPY_ROUTING_PREFERENCES`). A joint that fails because of one says so (`FIT_MEP_JOINTS`) (#2116).
- **A room can be asked for by its name** in the paths of travel report, and when paths are drawn: *Office*, *Office 201* or *201* (#2117).
- **A room with a curved wall is measured with the curve in it**, a round room too (`REPORT_ROOM_SPACE_DATA`). A room's or a space's number is printed once,
  there and in the space loads, the HVAC zones and the heating and cooling loads run (#2118).
- **A flat oval duct is sized on the oval's own area** (`AUTO_SIZE_MEP`): it came out a size too small and its speed too low. One that no size fits is refused by its id (#2437).
- **Opening a family for editing names the file it replaced in the folder** (`OPEN_FAMILY_FOR_EDITING`). It is still replaced (#2120).

### Tools that say what really moved, and why an element was left out, 28 December 2026 (partly run on Revit 2024)

Each tool named here is DRAFT and says so when it runs. The checks owed are [Group UT](docs/needs-checking/group-ut.md).

- **Nine tools count an element only where it stands after the change** (offset, align, move annotation, arrange tags, flip, flow
  arrows, offset a part of a run, copies round a point, a colour legend). One that Revit left behind is named with the reason,
  and a pinned one is not tried (#2391).
- **A desk that stays on its level is refused with the right reason**: its Elevation from Level is read-only (#2392).
- **New conduit and pipe are drawn only at a size their standard has**; another is refused with the nearest sizes named. A cable tray
  keeps any size, as in Revit, and the reply says when the project does not list it (#2393).
- **Room tags, L-shaped tag leaders, rotate, mirror, renumber and category visibility say why** an element or category was left out: pinned,
  no such parameter, or the view template that holds the setting, by its name (#2424).
- **Energy, mechanical, structural and reinforcement settings are written all together or not at all**, and a refused call reads *REFUSED* (#2453).
- **A flex of a family with no labelled dimension says that no size could be compared** (`FLEX_FAMILY`). It had said *NOT EVERYTHING
  HELD* with no trial marked (#2459).
- **"Copy these ducts 500 mm to the right" now copies them.** It had reached the tool that moves the ducts themselves. The move tool's own words
  are as they were (#2394).
- **One wall copied round a point can close into a square or a ring of joined walls** (`COPY_ELEMENTS`). Each copy is now turned before it is brought
  to its place, also when a copy onto levels is turned (#2483).
- The summary of a long method says how many of its tools are not PROVEN and names three. Each stage still prints the status of every tool it uses (#2053).
- **A view copied from another project says how many elements were hidden in it and stayed behind**, and a view name the file has not
  got is answered with the names it has (#2455).

### A refusal says why, 27 December 2026 (partly run on Revit 2024)

Found in a run on Revit 2024. Four of these tools were proved and are DRAFT again until they are proved again. The checks owed are
[Group UR](docs/needs-checking/group-ur.md); 23 more tools with the same fault are listed in #2424.

- **What a view does not show is no longer counted as missing a tag there** (`FIND_UNTAGGED_ELEMENTS`), nor is a category that is turned off there. Every duct of a model asked
  about one plan came back as 1,016 without a tag; the ones on other floors are now a number of their own (#2416).
- **A duct or pipe that is not split says why** (`SPLIT_MEP_RUN`), with its length and the distance asked (#2417).
- **Spaces with no load are told the one real reason** (`READ_SPACE_LOADS`), once, with the count. Loads never calculated had been
  read as volumes turned off (#2418).
- What is handed in to be duplicated and is no view is named, and refused (`DUPLICATE_VIEWS`) (#2419).
- Spaces nobody gave a zone are counted as in no zone, not in one called *Default* (`COUNT_BY_SPATIAL_CONTAINER`) (#2420).
- A match word the system search does not know is refused, not answered with 0 (`SELECT_BY_MEP_SYSTEM`) (#2421).
- **Sheets asked for with no title block are refused, with the title blocks the project has** (`CREATE_SHEETS`) (#2422).
- **A pipe insulation type on ducts is refused once, before anything is written**, naming the types ducts take
  (`SET_MEP_INSULATION`) (#2423).
- **Tagging a full plan reads everything first and stops in time** (`TAG_ELEMENTS_IN_VIEW`). After 30 seconds it keeps what it
  tagged and says how many are left; the same call again goes on. 191 ducts of one plan took six calls, none tagged twice; the time is
  Revit's own, up to a second for each tag (#2415).
- A structural or reinforcement setting that is already so reads NOTHING CHANGED, not KEPT (`SET_STRUCTURAL_SETTINGS`,
  `SET_REINFORCEMENT_SETTINGS`) (#2429, #2430).
- **Checking many valves or many units no longer opens the whole model for each one** (`CHECK_VALVE_ACCESSIBILITY`,
  `CHECK_EQUIPMENT_CLEARANCE`). 126 valves had run past the time limit with no answer; 100 now take 2 seconds (#2431).
- **Only what the view shows is tagged** (`TAG_ELEMENTS_IN_VIEW`). Given every duct of a model for one plan, it had put tags on ducts of
  other floors that nobody could see. They are left alone and counted now, and a call where nothing given is shown is refused. The
  reinforcement symbols (`PLACE_REINFORCEMENT_SYMBOLS`) do the same, not run in Revit yet; six more tools are listed in #2451. A 3D view that is not locked is refused in plain words (#2449).
- **A tag the view hides counts as a tag** in `FIND_UNTAGGED_ELEMENTS` too, and both tools say how many are hidden (#2450).

### Duct, pipe and tray sizes and two slow reads, repaired 27 December 2026 (partly run on Revit 2024)

Each was seen on Revit 2024 and repaired without it. The checks owed are [Group US](docs/needs-checking/group-us.md).

- **The speed in a lined duct is worked out on its free size**, inside the lining (`MEASURE_MEP_VELOCITY`): a lined 14"x4" duct read
  9.1 m/s where Revit says 20.95. It says how many ducts are lined, what a disagreement with Revit means, and names a duct whose
  lining leaves no room for air. A duct without lining keeps its figure (#2435).
- **A lined duct gets a size with room for its lining** (`AUTO_SIZE_MEP`, DRAFT again): before, it was given one too small (#2436).
- **Every duct and pipe that carries a flow is sized** (`AUTO_SIZE_MEP`, `AUTO_SIZE_PIPE`): the flows are read before the first size is
  written. Read one by one between the writes, 5 of 8 ducts were left alone as having no flow (#2443, #2444).
- A cable tray set to a size the project does not list is still set, and the reply says so, with the nearest two (`SET_MEP_SIZE`) (#2442).
- **Resizing a duct says what can happen to its flow** (`SET_MEP_SIZE`, `AUTO_SIZE_MEP`). For some sizes Revit 2024 leaves a whole system
  with no flow once the change is kept. The reply says to read the flow before sizing again, and that Undo brings it back (#2446).
- **What is on the sheets stops by itself in time** (`LIST_VIEWS_ON_SHEET`, DRAFT again): it gives the sheets it read and names
  every one it did not, where a big project got no answer at all. One view by name is looked for by name first (#2438).
- **Which views show an element does the same** (`FIND_VIEWS_SHOWING_ELEMENT`), with the views on sheets asked first, and gives
  every sheet of a legend, not only one (#2439).
- A room that is placed but not enclosed says so, and what to look at (`FILTER_ELEMENTS_IN_ROOM`) (#2440).

### New view tools and options, 27 December 2026 (partly run on Revit 2024)

Each is DRAFT and says so when it runs. The checks owed are [Group UG](docs/needs-checking/group-ug.md).

- **Turn a plan view's crop region** (`ROTATE_VIEW_CROP`, new): by an angle, to stand as another plan does, or back to square
  (#2191).
- **Draw a reference section, callout or elevation** (`CREATE_REFERENCE_VIEW`, new) that opens a view already in the project
  (#2220).
- **Convert model lines to detail lines, and back** (`CONVERT_LINES`, new). Separation lines and lines that carry a dimension or a
  tag are left out by name (#2221).
- **Make an exploded 3D view** (`DISPLACE_ELEMENTS`, new): elements are drawn away from where they are in one 3D view, and put back.
  Nothing in the model moves (#2222).
- **Apply View Filter** takes several filters and several views in one go, with one Undo (#2168).
- **Duplicate Views** gives the copy of a view template its name in the same job (#2167).
- **Report View Filters** reads several views at once and names a view that was not found. It and **Report Category Overrides**,
  which reads one view, now take the view under either of the two names they used apart (#2170).
- **Find Views**, **Select View Templates** and **Describe Elements** give a view's name and its id together (#2148).

### New tools and options, 27 December 2026 (partly run on Revit 2024)

Each is DRAFT and says so when it runs. The checks owed are [Group UF](docs/needs-checking/group-uf.md).

- **Move a wall's end** (`MOVE_WALL_ENDS`, new): to a point, to a new length, or trim and extend one wall or many to a wall, a
  grid, a line or a reference plane. The other end and the doors stay (#2178, #2229).
- **Change the outline of a floor or ceiling that is already there** (`EDIT_FLOOR_BOUNDARY`, new, Revit 2022 and later): it keeps
  its id, type, height and what hangs on it. Revit 2020 and 2021 give an add-in no way in (#2179).
- **Create Wall** can leave the ends of a new wall not joined (#2173).
- **Create Opening** takes the floor or wall by its id, and cuts a wall along an arc (#2193, #2171).
- **Replace Material** can leave out the types behind the elements Revit names (#2187).
- **Place Rooms** gives rooms and spaces at points their names and numbers in one go (#2189).
- **Add Curtain Grid Lines** and **Set Curtain Panel Type** can do the same on several curtain walls at once (#2190).

### Repaired after a run on Revit 2024, 27 December 2026

The tools below were run on a scratch model, and what went wrong was put right. Most were run again; what was not is in Groups
[UF](docs/needs-checking/group-uf.md), [UG](docs/needs-checking/group-ug.md) and [TU](docs/needs-checking/group-tu.md). Each is DRAFT.

- **Move a wall's end** leaves a wall alone when a partition ends on the piece that would go, says which wall holds a corner and what
  to do, and lets a wall that was moved before swing round with its doors (#2337).
- **Change the outline of a floor or ceiling**, **Move Elements** and **Disallow Join** say that an element is in a group, and which,
  where they said it was pinned (#2337).
- **Place Rooms** takes names and numbers parted by semicolons, so a name may hold a comma (#2337).
- **Replace Material** says REFUSED when a type to leave out is not found, not that nothing changed (#2337).
- **Turn a plan view's crop region** says which way the drawing looks turned: it is the other way from the crop (#2339).
- **Draw a reference elevation** points its arrow the way the elevation looks (#2339).
- **Make an exploded 3D view** takes a wall's doors and windows with it, and names what Revit will not take (#2339).
- **Set View Crop** takes a shape typed as its corners (#2339).
- **Upgrade Family Files** and **Export Families** still replace a file that is already in the folder, and now name each one they
  replaced. Say `overwrite=false` to leave them (#2351).
- **Create Extrusion Roof** refuses a profile that crosses, touches or goes back over itself, naming where. Revit 2024 makes a
  roof from one that crosses (#2357).
- **Create Edge Sweeps** says REFUSED for a fascia, gutter or slab edge type the project has not got (#2358).

### Placing tools and reports, repaired 27 December 2026 (partly run on Revit 2024)

Each is DRAFT and says so when it runs. What ran and what is owed is [Group UO](docs/needs-checking/group-uo.md).

- **Report MEP Pressure Drop** gives L/s, m/s, Pa and Pa/m beside Revit's own numbers, the highest total first. It says when no
  system has the name, and when a system has no critical path (#2371).
- **Report Duct Weight** rounds to a gram and gives the total in kilograms.
- **Place Line Based Family** also places a line-based family that is not structural on its level, and a line-based detail item in a
  view. A family of another kind is refused by the name of the tool that does it.
- **Place Fabric Sheet** puts a sheet the slab's edge cuts where it was asked and says what is left of it, works on a slab that never held
  one, and leaves nothing behind when it refuses.
- **Place Adaptive Components** refuses a wrong number of points, or points all in one place, with nothing changed.
- **Create From Room Boundaries** does not lay a second floor or ceiling of the same type at the same height; it names the one that is there.
  Say `evenIfThere=true` to have it all the same (#2395).
- **Report View Filters** over every view in brief no longer counts what each filter catches, and counting stops after 20 seconds
  (#2195).
- **Place Hosted Family**, **Place Accessory on Run**, **Place Flow Arrows**, **Place Reinforcement Symbols** and **Place Span Direction
  Symbols** change nothing when they place nothing. Flow Arrows says why a run took no arrow,
  one end that knows the flow direction is enough, a second run does not lay arrows on the first ones,
  and a duct the view does not show gets none.
- **A reply has a limit.** Past about 60,000 characters its tables and lists share the room and say what was left out; what was found, refused
  or failed is never cut, a card's long `report` aside. One long text of data shows its start and which tool reads it whole, and a single element is no longer printed
  as its class (#2388).

### Create Similar and two rebar tools, 27 December 2026 (only partly run in Revit)

Each is DRAFT and says so when it runs. The checks owed are [Group UJ](docs/needs-checking/group-uj.md).

- **Create Similar** (`CREATE_SIMILAR`, new): one more element like the selected one, with its type and its settings, at a place that
  is typed. A door may go in another wall; a copied wall leaves its doors behind (#2230).
- **Rebar bending detail** (`PLACE_REBAR_BENDING_DETAIL`, new, Revit 2024 and later): the bent shape with its leg lengths, beside
  each selected bar in a plan, a section or an elevation (#2227).
- **Free-form rebar** (`PLACE_FREE_FORM_REBAR`, new): bars in a concrete host along drawn lines and arcs or typed points. It does not
  work them out from a curved face, and says so (#2228).

### New family tools and options, 27 December 2026 (only partly run in Revit)

Each is DRAFT and says so when it runs. Most ran once in Revit 2024 the same day, in a scratch family; what that run found is
repaired, and most of the repairs ran there too. What was seen and what is still owed is [Group UH](docs/needs-checking/group-uh.md).

- **Change where a family form starts and ends** (`SET_FAMILY_FORM_ENDS`, new): an extrusion, a blend or a revolve that is already
  there, with its id, material and cuts kept. It says where the form lay and lies, and when the volume of a cut changed. Its
  profile stays yours to edit by hand: Revit lets no add-in do that in a family (#2213).
- **Pick a loaded family by its name** (`SELECT_LOADED_FAMILY`, new), ready to delete; **Find Purgeable** prints each id (#2211).
- **Set Family Formula** takes several formulas in one call and one Undo, and works out again every formula that uses one of
  them (#2157).
- **Combine Family Forms** names the void that cannot cut, and where it nearly meets a face (#2214).
- **Report Family Forms** and **Flex Family** give the finished size once the voids have cut, in one type or in every type (#2216).
- **A family parameter with a formula** is now known as one when Revit itself denies it: **Set Family Type Values** and **Flex Family**
  refuse it by name, **Label Family Dimension** says the formula is why, **Label Family Radius** labels it and puts the formula
  back, and **Report Family Type Catalog** leaves it out. Run once in Revit 2024, not proved.
- **Set Family Connector Roles** takes a setting for each connector, so In on one and Out on the other is one call (#1995).
- **Label Family Radius** labels a blend's base and top circles (#1995).
- **Lock Form Sketch to Planes** holds the two end shapes of a swept blend (#1995).

### Conduit sizes, moves and a material swap, 27 December 2026 (partly run on Revit 2024)

The checks, and what was seen, are [Group UM](docs/needs-checking/group-um.md). Each tool is DRAFT.

- **PLEASE CHECK, IF YOU HAVE USED REPLACE MATERIAL: a wall, floor, roof or ceiling type whose material was swapped with it has to
  have its core lines checked, in Edit Type > Structure > Edit.** Until now it put every layer of the type inside the core and did
  not say so. A wall set out by its core moves with it, and dimensions to the core follow. Look also at the layer ticked Variable on
  a sloped roof or floor, and at a wall type split into regions. Swapping the material back does not repair it. The tool now
  changes the material alone, reads everything else back, and puts a type back whole, by name, where it cannot (#2390).
- **Set MEP Size** refuses a conduit size that is not in the conduit's own list, and names the nearest: 40 mm on a Rigid Metal
  Conduit is refused, *nearest are 35 and 41 mm*. A size that is already so is answered *NOTHING CHANGED* (#2396).
- **Move Elements, Move to Ray Hit and Snap to Grid** count only what stands where it was sent. A desk that stays on its level was
  counted as moved to the ceiling. When nothing moved, nothing is kept (#2397).
- **Flex Family** says first when a solid disappears at one of the sizes, and which one, and that size does not hold; it had only
  counted one solid fewer (#2400).
- **Check Surface Fit** names the surface and how far off it is, and says when a unit is inside a slab. **Edit Railing** refuses a
  railing with no host whole when it is asked for a reset. **Read Ceiling Grid** says when it was given something that is not a
  ceiling. **Delete Elements** lists twenty ids and how many more, not thousands (#2398).

### Views copied from another project, 27 December 2026 (run in part in Revit 2024)

Both tools are DRAFT. The checks owed are [Group UL](docs/needs-checking/group-ul.md).

- **Transfer Views Between Documents** and **Insert Views From File**: one drafting view or legend asked for is one view here, with
  what is drawn in it once. Before, Revit 2024 brought a second view. A copy that still brings two, or its contents twice, is
  taken back and named (#2381).
- **Transfer Views Between Documents** gives the name each view has here, and says when one of that name was here already. A kind of
  view it does not copy is refused, with the four it does (#2382).

### Repaired on 2026-12-26 (only partly run in Revit)

A round of repairs to faults that people and earlier checks had filed, with a few more on 27 December. **Part of it ran in Revit
2024 on 26 and 27 December**; Groups [UB](docs/needs-checking/group-ub.md), [UC](docs/needs-checking/group-uc.md) and
[UE](docs/needs-checking/group-ue.md) hold what was seen and what is still owed. Those runs prove no tool. **Not run in Revit:** any
other release than 2024, a shared model, and what was merged after those runs: the two lines below on what nobody can pick by
hand and on Zoom, the one on the report of family size tables, the two on a refused formula and a refused size table, and the one on naming the step before. The installer's checks are
[Group UD](docs/needs-checking/group-ud.md). A tool whose code moved is DRAFT again and still runs.

**Installing and removing**

- **Uninstalling** asks you to close Claude first when Heron is in Claude Code, and names the one command to use if something
  is left. When one Revit could not be cleared, Heron's folder and its uninstaller stay, so you can run it again. If Revit is
  opened meanwhile, a box says that it waits for Revit to be closed, with Retry and Cancel.
- **When an install, a removal or a rollback is refused**, the installer gives the whole reason and what to do, not only the end of
  the sentence. If a program held one of Heron's files open, the
  next uninstall clears what was left and never touches a file of your own in that folder.
- **The installer's window** asks before it stops an install that is running, closes freely while it only waits for Revit, and
  keeps its buttons in sight after a long report.
- **A Revit on another drive** or in another folder is found.
- **Updating Heron** asks you to close Claude first when Claude uses Heron. You can look again, update anyway, or cancel with
  nothing changed. The update page says the same.

**Deleting**

- **Find Duplicates** no longer calls two different things copies because they share a type and a middle point. It never
  hands on a part of a family, group, assembly or stacked wall. It says which one is kept, warns first about an extra that has
  connections, hosted elements, insulation or tags, and refuses a tolerance over 500 mm. The centre line Revit draws itself in
  a pipe, duct, cable tray, conduit or fabrication part is not named as something to lose.
- **Delete Elements** counts what else went rightly, also when Revit refuses some of what you asked for. A view that is in
  front is named, with *open another view first*, and each refused element comes with Revit's reason in plain words.
- **After a change that deletes a view, a type or a family**, Heron no longer promises that Ctrl+Z brings everything back. It
  offers Ctrl+Z only when something changed in the model, never for an export, a save or a sync.
- **What a change deleted, and which elements Revit refused**, are named by category and name, and kept in the run record. After
  a big delete the reply shows the first 100 elements and says where the rest is; what was refused is always shown in full.

- **Pinned elements:** by Revit's own reference a pinned element is deleted without a warning on Revit 2020 to 2025, and may be
  refused on 2026 and later. Heron now says how many of the elements are pinned, and names them, before you say yes, in the
  Delete box and in its answer. What it deletes is the same.

**Settings**

- **Heron now always keeps Changes, Admin, Publish and Ask to Delete as you leave them**
  ([D-254](docs/decisions/D-254.md)). A row called *Remember my switches*, there for a short time in builds between two
  releases, is gone from Settings.
- **Nothing turns on when Revit starts.** Your switches come back only when you press **Heron** on the ribbon, and not in a
  Revit where a chat has already worked. If Heron had to forget them while no window was open, Settings says it once.
- **If you had turned that row off**, note that Heron now saves a switch each time you press it. Leave them on their safe side
  before you close Revit if you want nothing to come back.
- **Removing Heron leaves your saved switches**, so installing it again brings them back at your first press of **Heron**.
- **The Settings button's hover text** is one short sentence.
- **The Settings window** is grouped, works from the keyboard, follows a light Revit (2024 and later) and fits a small
  screen. Bridge Status and the Heron button's hover text say which of these switches are on.
- **Heron's other windows** fit a small or 200 % screen too: the middle scrolls and the buttons stay in sight. A ring shows
  which button the keyboard is on, in every window and pane.
- **When Bridge Status cannot connect**, it shows the whole reason and keeps it until your next press.
- **A switch your office holds off** says so, instead of telling you to answer a question that never opens.
- **A saved command** that is saved again while it is open shows its new questions at once and keeps what you typed. In a narrow
  Commands pane the note about when Revit asks first is no longer cut off.

**In the chat**

- **When Revit freezes**, the chat comes back at its time limit. When Revit was closed during a job, Heron says no result will
  come. A long job no longer keeps other chats waiting; they are told since when Revit is busy and how long is left.
- **After you press Delete, Close or Keep in time**, the chat is no longer told that nothing is deleted or closed. It says that
  Revit is still carrying it out and that how it ended is not known yet. A change sent meanwhile is told the same, and no longer
  that a box is open. After you click in Revit, Heron no longer says that it waits for your click.
- **A list is read from the model your chat works on**, also when another model is in front: sheets, views, levels, rooms,
  schedules, families, links and the rest. You no longer have to bring your model forward first. If it is closed, Heron says so
  instead of reading another project; on Revit 2024 and later a copy of the same project can still answer. It works too when two
  open files have the same name, and a new model never saved is no longer taken for your saved file of that name.
- **Select by Category** needs your chat's model in front. If another one is there, nothing is selected and Heron says which model to
  bring forward. Before, it could change the selection in the other file.
- **Isolate, hide, reset and moving elements** need it in front too. If another model is there, nothing is hidden or worked out in it,
  and Heron says which one to bring forward. Before, the view of the other model could change first.
- **Select and Zoom in the Activity pane** go by the file a change was made in, not only by its name. With two open files of one name
  they no longer select in the other one: the pane says which model to bring forward. For a change made before this version, they
  refuse when two open models have its name.
- **Select and Zoom leave out what nobody can pick by hand**, such as a view template, and say how many. When nothing is left to
  select, they say so and your selection stays as it is.
- **When no open view shows the elements**, Zoom says so in short plain words and tells you to open a view of their level.
- **A chat that works on a model never saved** no longer goes over to a saved project of the same name when its own model is closed.
  Before, a change could be made in that other project. Save the chat's model yourself for the first time, and on Revit 2020 to 2023,
  or in a family, Heron asks you to say *use this model* once.
- **Closing one of two open models of the same name** no longer takes the name of the other one off Heron's banner.
- **After you save a model yourself under a new name or in another folder**, Heron may ask you to say *use this model* before it
  goes on. In a project on Revit 2024 and later the lists still answer without that. Opening the same file through a path
  typed in other capitals no longer makes it another model.
- **When a Revit box stops a job**, Heron still shows what the tool had read. A stopped change leaves a run record.
- **A value a tool cannot use** is said, and Heron never advises running a change again after it was made.
- **A model or family opened from an older release** is no longer called saved while its file is still the old one.
- **Listing what Heron can do** takes seconds instead of close to a minute, a chat answers while another one is
  writing, and two chats started together no longer fill the search list twice.
- **When a tool says no for a reason of its own**, Heron tells it as a refusal in the tool's own words in many more cases,
  instead of as a crash. A search that refuses what you asked, such as a match word it does not know, says REFUSED and why,
  not 0 found. Create MEP Runs' list of wrongly typed runs now reads as refused, and a stop that can carry Revit's own words reads
  as a crash.
- **When Revit refuses a formula** on a family parameter that already has one, the reply and the run record now say REFUSED instead
  of KEPT. The energy, mechanical, structural and reinforcement settings tools say REFUSED too when Revit refuses a value and nothing
  was changed.
- **When a size table import is refused**, the reply and the run record say REFUSED, with the reason, whether or not the family had a
  table. So do a new pipe segment, dimensions on rooms, flips and a snap to a grid that could not be done as asked.
- **A tool can no longer press Heron's own ribbon button.** Revit's commands and other add-ins' buttons work as before.
- **When one step works on what the step before it found**, the chat can name that step by the tool's own name, such as `FIND_VIEWS`.
  Before, only `find-views` was taken and the call had to be sent again. A step that is not the one named is still refused.
- **A lookup that has to wait** no longer says the chat is just starting when it is not.
- **The gap report** no longer counts a refusal as a fault in Heron, whether Revit or Heron said no. It and `heron_diagnose` may
  show a warning they did not show before: about 20 codes that nothing sorted are now sorted as faults or as not sure. The
  Model Dashboard opens its page once.
- **Heron stays quick** on models that raise many thousands of warnings. It lets go of most of the memory that each newly used
  tool kept until Revit was closed, and prepares a tool once, whether you fill in its optional box or not.

**Pictures and views**

- **A picture of a region** has the shape of that region, and grids and levels stop at its edges. In a shared model Heron never
  touches your grids or levels: those that cross the region are left out and named. With a linked model in the picture, Heron
  warns that places in mm read off it may not hold.
- **A picture of parts of a family** shows those parts, and one wrong id no longer stops a picture. A picture of elements that
  comes out very tall says to give fewer of them, or to picture an elevation.
- **Highlight, reset graphics, category switches, worksets, crop, drafting views, plan views, wall elevations and room
  elevations** do what they say or say what they left; an area or site plan is refused instead of becoming a floor plan.
- **Room elevations, assembly views, copied views and imported images** leave nothing empty behind when Revit refuses.
- **Report View Filters** no longer calls a filter that hides elements empty, and **Report Category Overrides** reads view templates.

**Making and changing**

- **Walls, beams, parts, railings, curtain grids, mirrors and materials:** Heron says why Revit refused, and counts only
  what really changed. A mirror line of two equal points is said.
- **Railings:** when Revit refuses one value, that railing, or that railing type, is left exactly as it was, and Heron says which
  value and why. The other railings are still changed.
- **Set Element Level** moves floors too; **Create Toposolid** uses the level's real height; **Flip Elements** can flip a work plane
  alone; a door in a curved wall is told that the wall is curved; **Create Property Line** reads bearings such as N45°30'E.
- **An adaptive component** that Revit refuses is no longer left in the model.

**Data and schedules**

- **Set Parameter Values By Id** says it wrote when it wrote by key, and names a value Revit stored differently. When
  Revit refuses values sent from a CSV or a table, Heron names the element and its row when it can find them, and elements
  deleted by such a change are listed by category and name when Heron could read them first. **Edit Text Values**
  can give types in different loadable families the same name.
- **Room limits, schedule fields, schedule filters and sorting, saved sets and workset names** change completely or stay as they
  were, and count each thing once.
- **Replace Material** looks at each element once, however often it is given, so a write Revit refused is not counted twice.
- **The transfer tools** say what Revit refused and what was not carried over, instead of calling it a name clash.

**MEP**

- **On Revit 2027 Heron can make an HVAC zone**, once you say which zone type. Without one it lists the types your project has.
- **Disconnect** sees a branch tapped into the side of a main and fabrication parts, and checks that each joint is really open.
- **Slope, wires and routing preferences:** an unknown word or ratio is refused, and the Tee or Tap choice is copied too.
- **Moving up to a ceiling twice** no longer goes on to the next surface. The flow and openings checks count every joint and service.

**Families**

- **A formula** that leaves a Yes/No on its old answer is told, with the sizes worked out from it. A size table names the
  column that is wrong, and a refused import leaves nothing behind.
- **The report of family size tables** in a project stops itself in time. It gives what it read and names the families it did not
  look at. One very slow family can still take too long.
- **When the last corner of a shape is moved onto the first**, Heron says so, with the distance: in family forms, filled regions, a
  family's detail and symbolic lines, and openings in a project.
- **Ask which material each form in a family has.** Heron lists it, says By Category where none is set, and names the family
  parameter it is linked to.
- **Freeform and filled region tools** draw the small and very flat arcs Revit can draw. Testing sizes no longer depends on the
  order they were typed in, and locking a form again adds only what is missing.

**Reading and reports**

- **What could not be read is said, never shown as 0 or none**: pipe schedules, room limits, templates, pressure drop,
  energy, clashes, warnings, linked models, grids, worksets, ceilings, family tables and more. A QA check says NO DATA there.
- **Ceiling height** gives each room under one ceiling its own height; the **room filter** no longer takes in the storey above.
- **Loads** come with their unit, flex duct is no longer weighed as sheet metal. Most reports, the load sheet, the 3D view,
  the Companion page and the sprinkler checks say a room's number once.
- **The dashboard** says how many elements have nothing to draw.
- **Groups, worksets and unused types** are read for every category and the whole model, and say when they are only a sample.

**For whoever builds Heron**

- **`heron-ready`** says which add-in build each Revit has and whether it is older than the folder; the installer says when Windows
  will not open a build folder; a failed signing puts the card back. **heron-guard** also protects the whole Heron
  folder in AppData, and lets more lines pass that only read.
- **Heron's log** says when compiled tools are being kept whole in Revit's memory, and why.
- **Four fabrication tools**, Change Fabrication Service Size among them, are checked against every Revit release when Heron is built, and **Heron's windows** are drawn and
  checked on a Windows machine when a change touches them, so a button that runs off a small screen is found earlier.
- **When Heron judges a package from outside**, everything that package depends on must be approved too, not just known by name.
- **Saved proving jobs for retired tools** are in an archive folder, so the jobs folder is easier to read. Nothing was deleted.
  Sixty other saved jobs name live tools again, and a test fails when a job names a tool Heron has not got.

**Plain words, and what a tool says about itself**

- **A plain sentence finds the right tool more often.** Some still do not, and those stay on the open list. New since:
  - *Pick all the air terminals* selects them, instead of offering to change their airflow.
  - Asking what the rooms on a level are called, whether a revision is numeric, or what function a wall has finds a report, not a
    tool that changes the model.
  - *Count mechanical equipment by family and type* counts it, and *list the wall types with their thickness* (or the floor types)
    finds the report of layers and thickness.
  - *This element cannot be deleted or moved - find out why* looks for who holds it, not for the delete tool.
  - Changing a wall's location line or function, or a room's key value, finds the tool that does it. So do *create many walls from a
    list of lines* and *disallow join at a wall end*.
  - *Link two connectors and set the primary one* no longer offers the tool that deletes connectors first.
  - A view's name or a note in quotes no longer decides which tool Heron picks: asking for a view called "Delete Later" finds the
    view, not the delete tool. Revit's own names in quotes, such as "Room Bounding", still count. A few sentences with a
    name in quotes now find a wrong tool, and are on the open list.
  - *Change these walls to another type* finds the tool that changes a type, *use tees not taps for this pipe type* the one that
    sets the routing, and *turn off "Crop Region Visible"* the one that has that setting.
  - *Is there a sheet named ...*, *pick the walls* (or the pipes) *with the Comments ...* and *put ... into the Mark of the selected
    doors* find the right tool, and so does *count all elements in the model by category*. Asking how a link is displayed, how many
    systems there are or which families are loaded finds a report, not a tool that changes the model.
- **Eleven sentences that sounded like the whole model** but worked only on your selection no longer start a tool by themselves.
  The tools now say that they work on what is selected.
- **What Heron says about its switches and about Ctrl+Z:** the Group Policy text and Heron's explanations say that your own
  press of the Heron button brings them back as you left them. The tool catalogue says that Ctrl+Z may not bring back
  a deleted view, type or family, and never takes back a save, a sync or an exported file.
- **Find Duplicates** asks what goes with an element of 1,000 at the most, and says which it did not look at. Two area
  boundary lines are compared by their area scheme.

### New pipe, duct and parameter tools, 27 December 2026 (run in part in Revit 2024)

Each is DRAFT and says so when it runs. The checks owed are [Group UI](docs/needs-checking/group-ui.md).

- **Set MEP Size** no longer gives a pipe a size its segment does not list: it is refused, with the nearest sizes named. A
  rounded size, 9.5 for 9.525, becomes the segment's own. A size typed in metres is refused too, and a run that came apart is
  named (#2330).
- **Set Parameter Values By Id** takes the element's id alone, and says which element it wrote on (#1995).
- **A list value by its word:** the same tool takes *Interior* for a wall type's Function, as Properties shows it (#2192).
- **Set which shared parameter file Revit uses** (`SET_SHARED_PARAMETER_FILE`, new). It stays set, for every project open in that
  Revit, and Ctrl+Z does not take it back (#2163).
- **Set the default type** (`SET_DEFAULT_TYPE`, new): the duct, pipe, wall, door, text or other type Revit starts with. **It
  does not hold yet:** Heron rolls it back, and the answer says so (#2223, #2349).
- **Add a pipe fluid** (`CREATE_PIPE_FLUID`, new) with your own temperatures, viscosities and densities. Heron fills none in
  (#2224).
- **Load or unload fabrication services** by name (`LOAD_FABRICATION_SERVICES`, new). You still choose the configuration in Revit
  (#2226).
- **Report Fabrication Setup** says in words that a project has no fabrication configuration, where it used to stop with
  Revit's own error.

### View filters and colours (2026-12-24, not run in Revit yet)

- **Report View Filters** reads a view template by its name, and says how many views follow it.
- **Report Category Overrides** names the colours that act on a linked model. It used to say nothing was
  overridden.
- **The Companion page's Load button** for filters said every view had none. It loads them now.

### Work that could have been lost or put in the wrong place

- **Compare Models** could close a model somebody had open, without saving it; an open file is now compared
  as it stands and stays open.
- **After a Save As Heron itself made**, the next change was refused as if another model were in front.
- **Set View Crop, Set Schedule Sorting, Set MEP Insulation, Fillet, Copy Routing Preferences and the
  create tools for beam systems, property lines and pipe segments** left half a change, or took away what was
  there, when Revit refused. Each now puts back what it found.
- **A dry run that deleted views really deleted them**, and said it had rolled back. Revit cannot undo some
  deletes once they are finished, so Heron now takes such a trial back before finishing it, and compares the
  whole model after every rollback (row 5b-2354, 2026-12-23, [Group UB](docs/needs-checking/group-ub.md)).
  With *Ask to Keep* on alone, a change that deletes a view, a type or a family is asked about in the Delete box,
  and an export that deletes one is refused. If Revit deletes more than that box listed while it finishes, the
  reply names it.
- **Place Accessory on Run** cut a level pipe before it found that an upright valve does not fit. It asks first.
- **Set View Workset Visibility** hid everything when a workset's name was typed wrongly.
- **Add Project Parameter** could turn an instance parameter into a type parameter on every category.
- **Exports to DWG, PDF, NWC and CSV** counted an old file as the new one; two views with one name wrote over
  each other.

### Answers that were wrong

- **Levels, views, schedules and sheets:** a level holding only ducts or pipes read as empty; sheets counted as
  views; each titleblock's hidden revision table counted as a schedule; one titleblock family in two sizes
  counted as two. A redundant room is told apart from one not enclosed, and a cloud link reads as loaded.
- **Checks on MEP:** a valve's or a unit's own insulation counted as blocking it; air terminals were followed
  through a fan coil unit; an oval duct's velocity was worked out as a rectangle's.
- **Loads and sprinklers:** the supply air is sized at the hour of the largest sensible heat, as the report says;
  a room that fits the spacing exactly no longer gets extra heads. Loads already written into Spaces should
  be worked out again.
- **Families:** five wrong verdicts in Check Family Standards; Flex Family names the size that is out and by how
  much; the family tools that work on one form take the
  number Revit shows as well as the long id.

### New tools, all DRAFT

- Link display settings (Revit 2024 and later), gbXML export, sheet collections (2025 and later), panel
  schedules edited, copy/monitored elements reported, views exported to DGN, DWF, STEP, STL, OBJ or SAT, fabrication parts
  exported to PCF, members added to or taken out of an assembly, fabrication connections checked.
- A **Navisworks model as a link** (2026 and later), copied sheets that bring their views (2023 and later), and a
  **fire damper** job method.

### In the chat and in Setup

- **Create Floor and five other tools** refused to run when a value they do not need was left out. They take
  it as not given again ([row 5b-2353](docs/fragment-issues/row-5b-2353.md)); found on a real job, 2026-12-22.
- **Replies arrive laid out**, a table on its own lines, and a Discard is never told as written.
- **A tool asked for by its own name is that tool**, never a delete with a similar name.
- **Run records say UTC** and show this PC's own time beside it.
- **Setup** says so when Claude's settings file is held by another program, instead of stopping.
- **Heron's guard refuses when it cannot start.** It let the edit through before.

### Taken out

- Four Python files nothing used - `heron_qa`, `heron_csharp`, `heron_apichanges`, `heron_packages` - and the
  skill-finder helper ([D-251](docs/decisions/D-251.md), **Proposed**: the owner has not signed it yet).

---

## v0.5.0 - 2026-12-04

**The release that turns the owner's answers of 2026-12-03 into Heron, signs fresh proofs for 37 tools on
Revit 2020 and 2024, and is the first a Claude Code plugin can be updated to.** 130 pull requests were
merged between the v0.4.0 tag and this release's own pull request (`git log --first-parent v0.4.0..`
lists them); three of them ([#1749](https://github.com/Ajmalpshaik/Heron-AI/pull/1749), [#1770](https://github.com/Ajmalpshaik/Heron-AI/pull/1770), [#1783](https://github.com/Ajmalpshaik/Heron-AI/pull/1783)) each combine finished pull requests of their own -
every one is listed at the end of this section.

### More tools usable in a chat

- **At this tag: 543 PROVEN, 82 DRAFT, 138 retired** (v0.4.0: 538, 79, 137). Every PROVEN tool's proof
  still matches its code, so all 543 are usable in a chat; of the 82 DRAFT, 26 only read or only change
  what is shown and still run, saying DRAFT, and 56 are refused until proved (v0.4.0: 26 and 53) - the
  [Revit tool catalogue](docs/guide/revit-tool-catalogue.md) marks each one.
- **From tag to tag:** 13 tools went from DRAFT to PROVEN; of the 9 new tools, 5 are PROVEN at this tag
  and 4 DRAFT; 13 went back from PROVEN to DRAFT, and 1 was retired. Of the 13 that went back, 12 had their
  code changed - fixed or widened - and changed code is proved again before a chat may use it to change
  a model (D-30); the 13th, Count Elements, kept its code and widened what it may read (elements found in
  a linked model, [D-217](docs/decisions/D-217.md)), which no run has covered yet. **Of those 13, the 7
  that change the model are refused until proved again** - Delete Elements, Place Rooms, Create Floor,
  Create Plan View, Set MEP Insulation, Label Family Dimension and Set Family Connector Roles - and the 6
  reads still run, saying DRAFT.
- **37 PROVEN tools carry a proof signed between 2026-12-02 and 2026-12-04**, each run on Revit 2020 or
  2024 - on scratch copies and Revit's samples, the pull requests say - and signed by the owner or on his
  word: 24 in the
  night run of 2026-12-03/04 ([#1764](https://github.com/Ajmalpshaik/Heron-AI/pull/1764)), 4 in [#1633](https://github.com/Ajmalpshaik/Heron-AI/pull/1633), 2 in [#1722](https://github.com/Ajmalpshaik/Heron-AI/pull/1722), and one each where a fix was proved in
  its own pull request ([#1772](https://github.com/Ajmalpshaik/Heron-AI/pull/1772), [#1777](https://github.com/Ajmalpshaik/Heron-AI/pull/1777), [#1782](https://github.com/Ajmalpshaik/Heron-AI/pull/1782), [#1789](https://github.com/Ajmalpshaik/Heron-AI/pull/1789), [#1795](https://github.com/Ajmalpshaik/Heron-AI/pull/1795), [#1796](https://github.com/Ajmalpshaik/Heron-AI/pull/1796), [#1814](https://github.com/Ajmalpshaik/Heron-AI/pull/1814)). Four more were proved
  and signed in [#1764](https://github.com/Ajmalpshaik/Heron-AI/pull/1764) and stay DRAFT until the owner lifts the `proof-held:` line on each: a floor, a
  plan view, MEP insulation and air terminals connected to a duct.
- **Proved on which Revit:** 314 tools carry a standing proof on Revit 2020, 239 on Revit 2024, and 1 on
  Revit 2026 (v0.4.0: 311, 235, 1). None is proved on 2021, 2022, 2023, 2025 or 2027.

### New for a modeller

- **Questions that used to land on a tool that changes the model now reach a read:** CAD layer names,
  and the lines on a CAD layer with both ends ([#1648](https://github.com/Ajmalpshaik/Heron-AI/pull/1648), [#1821](https://github.com/Ajmalpshaik/Heron-AI/pull/1821)); printer paper sizes ([#1648](https://github.com/Ajmalpshaik/Heron-AI/pull/1648)); grids and
  levels 3D or 2D in a view, and what holds a material ([#1655](https://github.com/Ajmalpshaik/Heron-AI/pull/1655)); HVAC zones and how high rooms go
  ([#1645](https://github.com/Ajmalpshaik/Heron-AI/pull/1645)); Manage > Project Parameters as a list ([#1749](https://github.com/Ajmalpshaik/Heron-AI/pull/1749)); air terminals joined to another air system
  ([#1749](https://github.com/Ajmalpshaik/Heron-AI/pull/1749)). Of these, the datum extents, material users, HVAC zones, room limits and project parameter
  reads are PROVEN at this tag; the CAD layer, paper size and air-system reads are DRAFT, and run.
- **Close a test model Heron made in this chat without saving** - never the window in front, and only
  after the modeller presses *Close without saving* in Revit's own box ([D-230](docs/decisions/D-230.md), [#1724](https://github.com/Ajmalpshaik/Heron-AI/pull/1724); DRAFT,
  refused until proved).
- **Add one named document to Heron's own store on this PC from the chat**, in two steps: it says where
  the file goes first, and adds it only on the modeller's OK ([D-239](docs/decisions/D-239.md), [#1707](https://github.com/Ajmalpshaik/Heron-AI/pull/1707)).
- **Open a file detached from central or with audit** ([#1749](https://github.com/Ajmalpshaik/Heron-AI/pull/1749)): the tool is PROVEN on a plain open
  ([#1814](https://github.com/Ajmalpshaik/Heron-AI/pull/1814)), and its detach and audit runs (Group SA's SA1 to SA4) are still owed. **Write a parameter that
  shows words** - a wall's Location Line as *Finish Face: Exterior* - and a key parameter by its key name
  ([#1749](https://github.com/Ajmalpshaik/Heron-AI/pull/1749)): PROVEN on the Location Line run ([#1764](https://github.com/Ajmalpshaik/Heron-AI/pull/1764)), the key-parameter run (SA8) still owed.
- **Structural floors and structural plans**, and insulation on duct and pipe fittings, accessories and
  flex ([#1732](https://github.com/Ajmalpshaik/Heron-AI/pull/1732)) - DRAFT and refused until proved: signed in [#1764](https://github.com/Ajmalpshaik/Heron-AI/pull/1764), held until the owner lifts their
  `proof-held:` lines; **a scope box on grids, levels and reference planes** when asked ([#1731](https://github.com/Ajmalpshaik/Heron-AI/pull/1731)); **a curtain
  system type's grids read** (DRAFT, runs) and **duplicate marks** on the Model Dashboard ([#1731](https://github.com/Ajmalpshaik/Heron-AI/pull/1731)); **a second set by
  ids** for the clearance check and the nearest search, the way Find Clashes takes it ([#1725](https://github.com/Ajmalpshaik/Heron-AI/pull/1725)).
- **Family connectors:** Pressure Drop, Fixture Units and Loss Coefficient set on a pipe connector, and
  every setting that changed listed ([#1573](https://github.com/Ajmalpshaik/Heron-AI/pull/1573), [#1601](https://github.com/Ajmalpshaik/Heron-AI/pull/1601), [#1644](https://github.com/Ajmalpshaik/Heron-AI/pull/1644), [#1802](https://github.com/Ajmalpshaik/Heron-AI/pull/1802)); each connector's Pressure Drop and
  Loss Coefficient read ([#1837](https://github.com/Ajmalpshaik/Heron-AI/pull/1837)); connector tests in fewer calls - a run joins the open connectors at its
  ends ([#1602](https://github.com/Ajmalpshaik/Heron-AI/pull/1602)). At this tag setting connector roles is DRAFT and refused until proved; reading them is
  DRAFT and runs.
- **Family pictures** with thin edges, an elevation framed on the family, and a chosen 3D side ([#1649](https://github.com/Ajmalpshaik/Heron-AI/pull/1649));
  **room, space and area tags** counted beside element tags ([#1798](https://github.com/Ajmalpshaik/Heron-AI/pull/1798)).
- **Rooms and devices:** a device in the ceiling void counts in the room below ([D-234](docs/decisions/D-234.md), [#1749](https://github.com/Ajmalpshaik/Heron-AI/pull/1749)), and each
  device can be listed with the room, space or zone it was counted in ([#1707](https://github.com/Ajmalpshaik/Heron-AI/pull/1707)); a door whose swing and
  From/To Room differ is described without calling either wrong, rooms are placed in every area of a
  level, and room tags count as tags ([#1694](https://github.com/Ajmalpshaik/Heron-AI/pull/1694)) - all three DRAFT; placing rooms is refused until proved.
- **MEP and loads:** Heron never moves an air terminal to connect it - a tap that would is rolled back and
  named; Connect Into is merged into Connect Air Terminals ([D-231](docs/decisions/D-231.md), [#1749](https://github.com/Ajmalpshaik/Heron-AI/pull/1749); DRAFT
  and refused until proved - signed in [#1764](https://github.com/Ajmalpshaik/Heron-AI/pull/1764), held like the floor above); the loads add the inside and
  outside air films and keep people as the fraction a density gives ([D-232](docs/decisions/D-232.md), [#1749](https://github.com/Ajmalpshaik/Heron-AI/pull/1749)).

### Fixed from field reports

- **A fan coil unit family built on Revit 2020 on 2026-12-01:** connector settings on pipe connectors
  ([#1573](https://github.com/Ajmalpshaik/Heron-AI/pull/1573), [#1601](https://github.com/Ajmalpshaik/Heron-AI/pull/1601)), three read-backs that misled - a rounded current, an electrical connector's system,
  a model text's depth ([#1603](https://github.com/Ajmalpshaik/Heron-AI/pull/1603)), shorter replies that name a card's constants instead of printing them
  ([#1598](https://github.com/Ajmalpshaik/Heron-AI/pull/1598)), and family pictures ([#1649](https://github.com/Ajmalpshaik/Heron-AI/pull/1649)).
- **A DRAFT's one run is not used up by a refusal that changed nothing** ([#1633](https://github.com/Ajmalpshaik/Heron-AI/pull/1633)).
- **The right elements are used:** a confirmed delete's second run takes the selection again ([#1596](https://github.com/Ajmalpshaik/Heron-AI/pull/1596)); a
  run binds what its own setup made ([#1610](https://github.com/Ajmalpshaik/Heron-AI/pull/1610)); a family a setup loaded no longer outranks the selection
  ([#1813](https://github.com/Ajmalpshaik/Heron-AI/pull/1813)).
- **Moving:** why a family form did not move, and the model group that holds it ([#1620](https://github.com/Ajmalpshaik/Heron-AI/pull/1620), [#1748](https://github.com/Ajmalpshaik/Heron-AI/pull/1748)); a pinned
  element is reported and the rest still move ([#1777](https://github.com/Ajmalpshaik/Heron-AI/pull/1777)); a link, an import and an elevation marker read
  back by their own position ([#1749](https://github.com/Ajmalpshaik/Heron-AI/pull/1749)).
- **Sizes and openings:** the sleeve check reads a service's size by Revit's built-in parameters, so a
  Revit in another language reads it too ([#1789](https://github.com/Ajmalpshaik/Heron-AI/pull/1789)); openings size a pipe and a conduit from the outside
  diameter ([#1770](https://github.com/Ajmalpshaik/Heron-AI/pull/1770), [#1795](https://github.com/Ajmalpshaik/Heron-AI/pull/1795)); Flex Family flexes a Duct Size or Pipe Size parameter ([#1796](https://github.com/Ajmalpshaik/Heron-AI/pull/1796)).
- **Reports and writes:** room elevations refuse a point in no room and take the view type asked ([#1782](https://github.com/Ajmalpshaik/Heron-AI/pull/1782));
  design options can read empty ([#1772](https://github.com/Ajmalpshaik/Heron-AI/pull/1772)); the dependency report never calls Revit's silence standalone
  ([#1614](https://github.com/Ajmalpshaik/Heron-AI/pull/1614)); CAD to DirectShape says why each solid was skipped ([#1618](https://github.com/Ajmalpshaik/Heron-AI/pull/1618)); Export CSV reads Level as the read
  does ([#1593](https://github.com/Ajmalpshaik/Heron-AI/pull/1593)); a damper asked into many joined ducts leaves alone a duct it cannot split ([#1803](https://github.com/Ajmalpshaik/Heron-AI/pull/1803)); Delete
  Elements says why Revit refused an element ([#1770](https://github.com/Ajmalpshaik/Heron-AI/pull/1770)) and names its own dry run as the count to agree to
  ([#1787](https://github.com/Ajmalpshaik/Heron-AI/pull/1787)). Of these, CAD to DirectShape, the damper and Delete Elements are DRAFT and refused until
  proved; takeoff surfaces, the fire farthest-point check, the sprinkler panel and the Companion page
  ([#1589](https://github.com/Ajmalpshaik/Heron-AI/pull/1589), [#1577](https://github.com/Ajmalpshaik/Heron-AI/pull/1577), [#1581](https://github.com/Ajmalpshaik/Heron-AI/pull/1581), [#1579](https://github.com/Ajmalpshaik/Heron-AI/pull/1579), [#1597](https://github.com/Ajmalpshaik/Heron-AI/pull/1597)).
- **Verdicts that told the truth only in part:** opening a view, and a Discard of work done outside the
  model, now say what still stands ([#1680](https://github.com/Ajmalpshaik/Heron-AI/pull/1680), [#1750](https://github.com/Ajmalpshaik/Heron-AI/pull/1750)).

### Safer and clearer in Revit

- **How the add-in guards changes** ([D-228](docs/decisions/D-228.md), [#1749](https://github.com/Ajmalpshaik/Heron-AI/pull/1749)): a card's status and proof are never a chat's to
  write; a move takes the selection first, then the active view, and the whole model only when asked;
  the Delete box lists Revit's own on lines of their own; a copy between projects keeps this project's
  types.
- **Never the wrong Revit or the wrong file:** the which-Revit list names each Revit's project, and an
  assumed Revit that closes stops the chat ([D-225](docs/decisions/D-225.md), [#1749](https://github.com/Ajmalpshaik/Heron-AI/pull/1749)); a move refuses another copy of the model or a
  Save As ([D-240](docs/decisions/D-240.md), [#1736](https://github.com/Ajmalpshaik/Heron-AI/pull/1736)); a chat never deletes a Revit link ([D-242](docs/decisions/D-242.md), [#1736](https://github.com/Ajmalpshaik/Heron-AI/pull/1736)).
- **Plain words mean what a modeller means:** *"put it back"* is Revit's own Undo ([D-226](docs/decisions/D-226.md)), and
  *"select all ducts"* is every duct unless *"in this view"* is said ([D-227](docs/decisions/D-227.md)) ([#1749](https://github.com/Ajmalpshaik/Heron-AI/pull/1749)).
- **A delete in a job method is tried first**, so the modeller's first yes names Revit's own count
  ([D-214](docs/decisions/D-214.md), [#1673](https://github.com/Ajmalpshaik/Heron-AI/pull/1673)).

### Asking in your own words

- **More requests reach the right tool:** card words from the owner's tool-finding tests and field
  reports ([#1619](https://github.com/Ajmalpshaik/Heron-AI/pull/1619), [#1628](https://github.com/Ajmalpshaik/Heron-AI/pull/1628), [#1647](https://github.com/Ajmalpshaik/Heron-AI/pull/1647), [#1657](https://github.com/Ajmalpshaik/Heron-AI/pull/1657), [#1755](https://github.com/Ajmalpshaik/Heron-AI/pull/1755), [#1773](https://github.com/Ajmalpshaik/Heron-AI/pull/1773), [#1799](https://github.com/Ajmalpshaik/Heron-AI/pull/1799), [#1820](https://github.com/Ajmalpshaik/Heron-AI/pull/1820), [#1823](https://github.com/Ajmalpshaik/Heron-AI/pull/1823), [#1830](https://github.com/Ajmalpshaik/Heron-AI/pull/1830), [#1791](https://github.com/Ajmalpshaik/Heron-AI/pull/1791),
  [#1792](https://github.com/Ajmalpshaik/Heron-AI/pull/1792), [#1793](https://github.com/Ajmalpshaik/Heron-AI/pull/1793), [#1794](https://github.com/Ajmalpshaik/Heron-AI/pull/1794), [#1624](https://github.com/Ajmalpshaik/Heron-AI/pull/1624)); shorter purposes on long read cards so short questions reach them
  ([#1681](https://github.com/Ajmalpshaik/Heron-AI/pull/1681), [#1683](https://github.com/Ajmalpshaik/Heron-AI/pull/1683)).
- **A job method is offered only for a request that says its words**, and a second method only when it
  matches as well ([D-216](docs/decisions/D-216.md), [#1674](https://github.com/Ajmalpshaik/Heron-AI/pull/1674), [#1643](https://github.com/Ajmalpshaik/Heron-AI/pull/1643)); each method's own sentences name the whole job ([D-244](docs/decisions/D-244.md),
  [#1749](https://github.com/Ajmalpshaik/Heron-AI/pull/1749)).
- **No "nothing here covers that" cut-off:** measured once on the built-in search, it does not separate
  off-topic questions, so it is not built ([D-222](docs/decisions/D-222.md), [#1717](https://github.com/Ajmalpshaik/Heron-AI/pull/1717)).

### The Setup, the plugin and the PC

- **Heron's client id is the neutral `heron-pc` in every install**, never a PC's name - the owner's answer
  to Q-100 ([D-224](docs/decisions/D-224.md), [#1718](https://github.com/Ajmalpshaik/Heron-AI/pull/1718)).
- **Two plugin versions at once:** Revit's Heron panel runs the newest installed version's saved-command
  runner ([#1615](https://github.com/Ajmalpshaik/Heron-AI/pull/1615)), and the newest version's cards build the shared store while an older chat still open
  only reads it ([D-223](docs/decisions/D-223.md), [#1717](https://github.com/Ajmalpshaik/Heron-AI/pull/1717)). **This is the first release that carries both fixes.**
- **The installer writes one audit line** per product it installs, updates or removes ([#1731](https://github.com/Ajmalpshaik/Heron-AI/pull/1731));
  `revit_health`'s command line reports a damaged discovery file instead of crashing ([#1611](https://github.com/Ajmalpshaik/Heron-AI/pull/1611)).

### Under the hood

- **31 decisions, [D-214](docs/decisions/D-214.md) to [D-244](docs/decisions/D-244.md), accepted on 2026-12-03** - the owner's answers across the open
  issues, each written in by the pull request that built it ([#1672](https://github.com/Ajmalpshaik/Heron-AI/pull/1672), [#1673](https://github.com/Ajmalpshaik/Heron-AI/pull/1673), [#1674](https://github.com/Ajmalpshaik/Heron-AI/pull/1674), [#1695](https://github.com/Ajmalpshaik/Heron-AI/pull/1695), [#1707](https://github.com/Ajmalpshaik/Heron-AI/pull/1707),
  [#1710](https://github.com/Ajmalpshaik/Heron-AI/pull/1710), [#1717](https://github.com/Ajmalpshaik/Heron-AI/pull/1717), [#1718](https://github.com/Ajmalpshaik/Heron-AI/pull/1718), [#1724](https://github.com/Ajmalpshaik/Heron-AI/pull/1724), [#1731](https://github.com/Ajmalpshaik/Heron-AI/pull/1731), [#1736](https://github.com/Ajmalpshaik/Heron-AI/pull/1736), [#1749](https://github.com/Ajmalpshaik/Heron-AI/pull/1749)).
- **Every owed Revit check matched to the proof its card holds today** - what is covered, what must run
  again on the card's current version, what is still owed ([#1667](https://github.com/Ajmalpshaik/Heron-AI/pull/1667), [#1665](https://github.com/Ajmalpshaik/Heron-AI/pull/1665), [#1668](https://github.com/Ajmalpshaik/Heron-AI/pull/1668), [#1664](https://github.com/Ajmalpshaik/Heron-AI/pull/1664), [#1661](https://github.com/Ajmalpshaik/Heron-AI/pull/1661),
  [#1662](https://github.com/Ajmalpshaik/Heron-AI/pull/1662), [#1666](https://github.com/Ajmalpshaik/Heron-AI/pull/1666), [#1660](https://github.com/Ajmalpshaik/Heron-AI/pull/1660), [#1659](https://github.com/Ajmalpshaik/Heron-AI/pull/1659), [#1658](https://github.com/Ajmalpshaik/Heron-AI/pull/1658), [#1678](https://github.com/Ajmalpshaik/Heron-AI/pull/1678), [#1677](https://github.com/Ajmalpshaik/Heron-AI/pull/1677), [#1679](https://github.com/Ajmalpshaik/Heron-AI/pull/1679), [#1676](https://github.com/Ajmalpshaik/Heron-AI/pull/1676), [#1675](https://github.com/Ajmalpshaik/Heron-AI/pull/1675), [#1652](https://github.com/Ajmalpshaik/Heron-AI/pull/1652), [#1783](https://github.com/Ajmalpshaik/Heron-AI/pull/1783),
  [#1781](https://github.com/Ajmalpshaik/Heron-AI/pull/1781)).
- **Proving tools:** job files for the next Revit nights ([#1749](https://github.com/Ajmalpshaik/Heron-AI/pull/1749), [#1740](https://github.com/Ajmalpshaik/Heron-AI/pull/1740)); batch-prove refuses a job still
  reading FILL IN ([#1785](https://github.com/Ajmalpshaik/Heron-AI/pull/1785)); the job generator takes element lists from the selection ([#1788](https://github.com/Ajmalpshaik/Heron-AI/pull/1788)); the command
  line hides code values as the chat does ([#1747](https://github.com/Ajmalpshaik/Heron-AI/pull/1747), [#1754](https://github.com/Ajmalpshaik/Heron-AI/pull/1754)); result units declared on number results
  ([#1749](https://github.com/Ajmalpshaik/Heron-AI/pull/1749), [#1770](https://github.com/Ajmalpshaik/Heron-AI/pull/1770)).
- **The version is 0.5.0** in `Directory.Build.props`, the bridge client and
  `platform/heron-products.json` - whose `manifestVersion` is also the plugin's version.

### Still owed

- **Not signed.** No code-signing certificate yet; the Setup's name says `unsigned` ([D-173](docs/decisions/D-173.md), [D-190](docs/decisions/D-190.md)).
- **No published Setup's own build has been seen loading in a Revit.** v0.4.0's Setup was built from that
  release's own files and not run on any PC, its release notes say; v0.3.0's was checked file by file
  and not installed into one (check OA13 in [Group OA](docs/needs-checking/group-oa.md)). The Revit runs
  of this release used Heron's add-in 0.4.0.0 deployed from a build of `main`. The v0.5.0 release notes
  say what was run with its Setup.
- **Revit 2021, 2022, 2023 and 2025 have never been run.** On 2026 and 2027 Heron is built and was
  installed by v0.2.0's Setup, with one tool proved on 2026 and none on 2027.
- **Ask to Delete ([D-197](docs/decisions/D-197.md)) is still recorded as built, not yet run in Revit.**
- **Delete Elements is DRAFT at this tag** - its code changed after its last proof - so a chat refuses it
  until it is proved again; the job methods that delete wait on it too.
- **The plugin:** still never installed from GitHub or on Windows
  ([Group RG](docs/needs-checking/group-rg.md), issue [#1531](https://github.com/Ajmalpshaik/Heron-AI/issues/1531));
  an update from 0.4.0 to this release is the first that can be tried (RG4); RG6 and RG7 need two releases
  that both carry the fixes above, so they wait for the release after this one. [D-212](docs/decisions/D-212.md) is still
  Proposed, and auto-update stays off until the owner answers it.

<details>
<summary>Every pull request merged between v0.4.0 and this release (130, and the 18 that three of them carry)</summary>

- [#1573](https://github.com/Ajmalpshaik/Heron-AI/pull/1573) 2026-12-01 - [5b-2111] Connector roles v6: a pipe connector's Pressure Drop
- [#1577](https://github.com/Ajmalpshaik/Heron-AI/pull/1577) 2026-12-01 - [S9] Fire farthest-point check skips outline corners inside holes
- [#1578](https://github.com/Ajmalpshaik/Heron-AI/pull/1578) 2026-12-01 - [S3] Regenerate ten skill proving plans
- [#1579](https://github.com/Ajmalpshaik/Heron-AI/pull/1579) 2026-12-01 - [S4] Companion: refuse negative Content-Length
- [#1581](https://github.com/Ajmalpshaik/Heron-AI/pull/1581) 2026-12-01 - [S10] Sprinkler recalculate keeps report folder
- [#1584](https://github.com/Ajmalpshaik/Heron-AI/pull/1584) 2026-12-01 - [S5] Model view loader: bool category index and offset guard
- [#1585](https://github.com/Ajmalpshaik/Heron-AI/pull/1585) 2026-12-01 - [S2] Tidy stale draft notes (proof-held, Group EN, family methods)
- [#1586](https://github.com/Ajmalpshaik/Heron-AI/pull/1586) 2026-12-01 - [S6] Bridge: prove and discover refusals
- [#1589](https://github.com/Ajmalpshaik/Heron-AI/pull/1589) 2026-12-01 - [S8] Takeoff surfaces: no-normal wall and roof curtain frames
- [#1592](https://github.com/Ajmalpshaik/Heron-AI/pull/1592) 2026-12-01 - [S7] Checker tools: check-gaps exit-3 reason, check-change committed branch
- [#1593](https://github.com/Ajmalpshaik/Heron-AI/pull/1593) 2026-12-01 - [S1] Export CSV reads Level like the read card; written is the result
- [#1596](https://github.com/Ajmalpshaik/Heron-AI/pull/1596) 2026-12-01 - [S1] Re-bind the selection on a confirmed delete's second run (5b-2100)
- [#1597](https://github.com/Ajmalpshaik/Heron-AI/pull/1597) 2026-12-01 - [S3] Companion dashboard: keep disabled buttons off, clear the 3D pick on a new model (5b-2104)
- [#1598](https://github.com/Ajmalpshaik/Heron-AI/pull/1598) 2026-12-01 - [5b-2113] Shorter door replies: name a card's constants and code tables, print a repeated report once
- [#1601](https://github.com/Ajmalpshaik/Heron-AI/pull/1601) 2026-12-01 - [5b-2112] Connector roles v7: a pipe connector's Flow Configuration Fixture Units
- [#1602](https://github.com/Ajmalpshaik/Heron-AI/pull/1602) 2026-12-01 - Connector tests in fewer calls: CREATE_MEP_RUNS joinEnds, the by-id route, the runs format
- [#1603](https://github.com/Ajmalpshaik/Heron-AI/pull/1603) 2026-12-01 - Three Revit 2020 read-backs that misled: ampere rounding, electrical connector, model-text box (rows 5b-2117-2119, Group RK)
- [#1605](https://github.com/Ajmalpshaik/Heron-AI/pull/1605) 2026-12-01 - [S19] Doc tidy: owed checks and stale row states
- [#1606](https://github.com/Ajmalpshaik/Heron-AI/pull/1606) 2026-12-01 - [S17] Add connector size may be left out; roof reach gap empty when not measured
- [#1610](https://github.com/Ajmalpshaik/Heron-AI/pull/1610) 2026-12-01 - [S21] A run binds what its own setup made (5b-2025, 5b-2056)
- [#1611](https://github.com/Ajmalpshaik/Heron-AI/pull/1611) 2026-12-01 - [S5] revit_health's command line reports a damaged discovery file instead of crashing (5b-2120)
- [#1614](https://github.com/Ajmalpshaik/Heron-AI/pull/1614) 2026-12-01 - [S15] Dependency report: Revit's silence is not 'standalone' (row 5b-2061, part)
- [#1615](https://github.com/Ajmalpshaik/Heron-AI/pull/1615) 2026-12-01 - [S23] Panel runs the newest plugin version's runner
- [#1618](https://github.com/Ajmalpshaik/Heron-AI/pull/1618) 2026-12-01 - [S20] Convert CAD to DirectShape: say why each solid was skipped
- [#1619](https://github.com/Ajmalpshaik/Heron-AI/pull/1619) 2026-12-01 - [S18] Routing words: walls reach roof, file version by path, object-style material
- [#1620](https://github.com/Ajmalpshaik/Heron-AI/pull/1620) 2026-12-01 - [S22] Move elements says why a family form did not move
- [#1622](https://github.com/Ajmalpshaik/Heron-AI/pull/1622) 2026-12-01 - [S24] A comma inside double quotes stays in one list item
- [#1624](https://github.com/Ajmalpshaik/Heron-AI/pull/1624) 2026-12-01 - [S25] check-connectivity reaches the read that answers it; IFC choice asked (row 132, part)
- [#1628](https://github.com/Ajmalpshaik/Heron-AI/pull/1628) 2026-12-01 - [S26] Routing words: select by type, roof pitch, walls reach roof, chairs oak, file central or local
- [#1633](https://github.com/Ajmalpshaik/Heron-AI/pull/1633) 2026-12-03 - [S27] Revit 2020 proofs: IR16, IR17, RJ, RK (RL1 not run); try-once keeps a refused run's chance (5b-2129)
- [#1635](https://github.com/Ajmalpshaik/Heron-AI/pull/1635) 2026-12-03 - [S31] Reply formatter: say what a part is after its label
- [#1636](https://github.com/Ajmalpshaik/Heron-AI/pull/1636) 2026-12-03 - [S34] Record Q-109: which knowledge stores a standards packet reads (WN-8, #1005)
- [#1643](https://github.com/Ajmalpshaik/Heron-AI/pull/1643) 2026-12-03 - [S33] Family method off 'which toilet has no exhaust'; rest to owner question Q-110
- [#1644](https://github.com/Ajmalpshaik/Heron-AI/pull/1644) 2026-12-03 - [S32] Connector roles v8: list every setting that changed
- [#1645](https://github.com/Ajmalpshaik/Heron-AI/pull/1645) 2026-12-03 - [S36] Zone and room-top reads; plain questions reach a read (#955)
- [#1647](https://github.com/Ajmalpshaik/Heron-AI/pull/1647) 2026-12-03 - [S30] Routing words: roof pitch, chairs material, architect's grids, curtain systems
- [#1648](https://github.com/Ajmalpshaik/Heron-AI/pull/1648) 2026-12-03 - [S37] Reads for CAD layer names and printer paper sizes (row 158)
- [#1649](https://github.com/Ajmalpshaik/Heron-AI/pull/1649) 2026-12-03 - [S35] Family pictures: thin edges, framed elevation, 3D side
- [#1652](https://github.com/Ajmalpshaik/Heron-AI/pull/1652) 2026-12-03 - [S39] Group OR: proofs matched to checks
- [#1653](https://github.com/Ajmalpshaik/Heron-AI/pull/1653) 2026-12-03 - [S41] Row 75 part (3) asked as owner question Q-111 (linked elements in the chain)
- [#1654](https://github.com/Ajmalpshaik/Heron-AI/pull/1654) 2026-12-03 - [S42] Stale row text in open fix issues
- [#1655](https://github.com/Ajmalpshaik/Heron-AI/pull/1655) 2026-12-03 - [S37b] Reads for grid 3D/2D in a view and what holds a material (row 158)
- [#1656](https://github.com/Ajmalpshaik/Heron-AI/pull/1656) 2026-12-03 - [S40] Work-notes index: fragment-review plan C01-C08 no longer "plan only"
- [#1657](https://github.com/Ajmalpshaik/Heron-AI/pull/1657) 2026-12-03 - [S38] Routing words: furniture material, connected to nothing, MEP schedules and counts, why it cannot be deleted
- [#1658](https://github.com/Ajmalpshaik/Heron-AI/pull/1658) 2026-12-03 - [R10] Revit-run reconciliation: #1575-#1651
- [#1659](https://github.com/Ajmalpshaik/Heron-AI/pull/1659) 2026-12-03 - [R9] Revit-run reconciliation: #1444-#1571
- [#1660](https://github.com/Ajmalpshaik/Heron-AI/pull/1660) 2026-12-03 - [R8] Revit-run reconciliation: #1363-#1443
- [#1661](https://github.com/Ajmalpshaik/Heron-AI/pull/1661) 2026-12-03 - [R5] Revit-run reconciliation: #1123-#1200
- [#1662](https://github.com/Ajmalpshaik/Heron-AI/pull/1662) 2026-12-03 - [R6] Revit-run reconciliation: #1201-#1297
- [#1664](https://github.com/Ajmalpshaik/Heron-AI/pull/1664) 2026-12-03 - [R4] Revit-run reconciliation: #1003-#1110
- [#1665](https://github.com/Ajmalpshaik/Heron-AI/pull/1665) 2026-12-03 - [R2] Revit-run reconciliation: #972-#987
- [#1666](https://github.com/Ajmalpshaik/Heron-AI/pull/1666) 2026-12-03 - [R7] Revit-run reconciliation: #1303-#1357
- [#1667](https://github.com/Ajmalpshaik/Heron-AI/pull/1667) 2026-12-03 - [R1] Revit-run reconciliation: #898-#971
- [#1668](https://github.com/Ajmalpshaik/Heron-AI/pull/1668) 2026-12-03 - [R3] Revit-run reconciliation: 988-1002
- [#1672](https://github.com/Ajmalpshaik/Heron-AI/pull/1672) 2026-12-03 - [S46] Linked elements read by a card that opts in (Q-111)
- [#1673](https://github.com/Ajmalpshaik/Heron-AI/pull/1673) 2026-12-03 - [S47] Delete methods try the delete first, so the first yes names Revit's count
- [#1674](https://github.com/Ajmalpshaik/Heron-AI/pull/1674) 2026-12-03 - [S45] Family methods only for family requests (Q-110 b)
- [#1675](https://github.com/Ajmalpshaik/Heron-AI/pull/1675) 2026-12-03 - [D5] Deep reconciliation: Group CC, DR9, 5b-1643
- [#1676](https://github.com/Ajmalpshaik/Heron-AI/pull/1676) 2026-12-03 - [D4] Deep reconciliation: #987
- [#1677](https://github.com/Ajmalpshaik/Heron-AI/pull/1677) 2026-12-03 - [D2] Deep reconciliation: #985
- [#1678](https://github.com/Ajmalpshaik/Heron-AI/pull/1678) 2026-12-03 - [D1] Deep reconciliation: #984
- [#1679](https://github.com/Ajmalpshaik/Heron-AI/pull/1679) 2026-12-03 - [D3] Deep reconciliation: #986
- [#1680](https://github.com/Ajmalpshaik/Heron-AI/pull/1680) 2026-12-03 - [S48] Discard or empty keep of outside work says it still stands
- [#1681](https://github.com/Ajmalpshaik/Heron-AI/pull/1681) 2026-12-03 - [S44] Shorten the purpose of five long read cards (Q-108)
- [#1683](https://github.com/Ajmalpshaik/Heron-AI/pull/1683) 2026-12-03 - [S43] Q-108 (a): shorter purpose on the select-by-value and datum cards; Q-107 (a)
- [#1694](https://github.com/Ajmalpshaik/Heron-AI/pull/1694) 2026-12-03 - [B10] #923 part A: door report's two facts, place-rooms repairs, room tags read, who names rooms
- [#1695](https://github.com/Ajmalpshaik/Heron-AI/pull/1695) 2026-12-03 - [B3] Record accepted decisions
- [#1707](https://github.com/Ajmalpshaik/Heron-AI/pull/1707) 2026-12-03 - [B15] Row 158's last three questions; Q-95 recorded; Q-96 add one named document from the chat
- [#1710](https://github.com/Ajmalpshaik/Heron-AI/pull/1710) 2026-12-03 - [B18] The owner's Q8 answers: plane colours default, status on every step, GFA sentence, Move says why, proofs count for what they ran
- [#1717](https://github.com/Ajmalpshaik/Heron-AI/pull/1717) 2026-12-03 - [B17] Close routing guards by design, drop the off-topic cut-off, newest plugin version keeps the store
- [#1718](https://github.com/Ajmalpshaik/Heron-AI/pull/1718) 2026-12-03 - [B17] Client id heron-pc in every install, not the owner's PC name (Q-100)
- [#1722](https://github.com/Ajmalpshaik/Heron-AI/pull/1722) 2026-12-03 - [L1203] Revit runs on the owner's laptop, 2026-12-03 - results, register rows, 3 cards signed, 6 new defect rows
- [#1724](https://github.com/Ajmalpshaik/Heron-AI/pull/1724) 2026-12-03 - [B19] Close a test model Heron made in this chat without saving, behind Revit's own box (D-230)
- [#1725](https://github.com/Ajmalpshaik/Heron-AI/pull/1725) 2026-12-03 - [B5] A second set by ids for the clearance check and the nearest search (row 135)
- [#1731](https://github.com/Ajmalpshaik/Heron-AI/pull/1731) 2026-12-03 - [B16] The owner's work-note answers recorded; installer audit line, scope box on datums, curtain system type read, duplicate marks
- [#1732](https://github.com/Ajmalpshaik/Heron-AI/pull/1732) 2026-12-03 - [B6] #919 part A: structural floor, structural plan, insulation on fittings; close 5b-1440 and 5b-1420
- [#1736](https://github.com/Ajmalpshaik/Heron-AI/pull/1736) 2026-12-03 - [B20] Move path check, strict prove, link-delete guard, one-request Finalize
- [#1740](https://github.com/Ajmalpshaik/Heron-AI/pull/1740) 2026-12-03 - [P2] Night job files for the DRAFT fragments
- [#1741](https://github.com/Ajmalpshaik/Heron-AI/pull/1741) 2026-12-03 - [C1] Register states matched to closed issues
- [#1747](https://github.com/Ajmalpshaik/Heron-AI/pull/1747) 2026-12-03 - [F2] Command line fragment run hides code values like the chat
- [#1748](https://github.com/Ajmalpshaik/Heron-AI/pull/1748) 2026-12-03 - [F3] Move elements names the model group, not a plane lock, in a family
- [#1749](https://github.com/Ajmalpshaik/Heron-AI/pull/1749) 2026-12-03 - [Parent] Eleven finished session PRs, merged together (2026-12-03)
  - carries [#1721](https://github.com/Ajmalpshaik/Heron-AI/pull/1721) - [B1] #910: how the add-in guards changes (D-228)
  - carries [#1726](https://github.com/Ajmalpshaik/Heron-AI/pull/1726) - [B12] Which-Revit list, closed Revit stop, try-once lease, select all ducts, put it back (#927, #928)
  - carries [#1708](https://github.com/Ajmalpshaik/Heron-AI/pull/1708) - [B9] Issue #922: no terminal moved by a tap, Connect Into merged, air-system and zone outdoor-air reads, air films and fractional people in the loads
  - carries [#1704](https://github.com/Ajmalpshaik/Heron-AI/pull/1704) - [B8] Family tools: the owner's answers on #920
  - carries [#1700](https://github.com/Ajmalpshaik/Heron-AI/pull/1700) - [B11] A ceiling-void device counts in the room below - three room tools keep one rule (its own pull request shows closed: its work, head 572f5b9, landed through #1749)
  - carries [#1734](https://github.com/Ajmalpshaik/Heron-AI/pull/1734) - [B13] Owner's routing answers on #929/#930/#931, a project parameter list, F43-2
  - carries [#1733](https://github.com/Ajmalpshaik/Heron-AI/pull/1733) - [B2] The owner's answers on #912, #913, #914: refusal role, result units, agent proof status, proof scope, ledger, queue
  - carries [#1737](https://github.com/Ajmalpshaik/Heron-AI/pull/1737) - [B14] Method words: each job method's own sentence names the whole job (D-244)
  - carries [#1709](https://github.com/Ajmalpshaik/Heron-AI/pull/1709) - [B4] Issue #917: move, move annotation, place answers and D-73
  - carries [#1735](https://github.com/Ajmalpshaik/Heron-AI/pull/1735) - [B7] Open a model detached or with audit; a list or key parameter by its words, every refusal with its reason
  - carries [#1739](https://github.com/Ajmalpshaik/Heron-AI/pull/1739) - [P1] Job file to re-prove the STALE fragments
- [#1750](https://github.com/Ajmalpshaik/Heron-AI/pull/1750) 2026-12-03 - [F1] Opening a view says the outside-the-model verdict, not KEPT
- [#1754](https://github.com/Ajmalpshaik/Heron-AI/pull/1754) 2026-12-03 - [F5] prove, plan and try-once hide code values
- [#1755](https://github.com/Ajmalpshaik/Heron-AI/pull/1755) 2026-12-03 - [F4] Routing words: IFC link and wall-roof questions; Q-113, Q-114
- [#1757](https://github.com/Ajmalpshaik/Heron-AI/pull/1757) 2026-12-03 - [Parent] Row 5b-2153 FIXED by #1747
- [#1758](https://github.com/Ajmalpshaik/Heron-AI/pull/1758) 2026-12-03 - [F3] Row 5b-2150 FIXED by #1748
- [#1764](https://github.com/Ajmalpshaik/Heron-AI/pull/1764) 2026-12-04 - [L1203N] Night re-proofs on the owner's laptop, 2026-12-03/04
- [#1770](https://github.com/Ajmalpshaik/Heron-AI/pull/1770) 2026-12-03 - [Parent] Combine #1760 #1761 #1762 (F8 pipe holes, F6 delete reason, F7 units)
  - carries [#1760](https://github.com/Ajmalpshaik/Heron-AI/pull/1760) - [F8] Pipe hole sized from outside diameter (row 5b-2055)
  - carries [#1761](https://github.com/Ajmalpshaik/Heron-AI/pull/1761) - [F6] Delete Elements says why Revit refused an element
  - carries [#1762](https://github.com/Ajmalpshaik/Heron-AI/pull/1762) - [F7] Result units, second pass: declare every unit the C# shows
- [#1772](https://github.com/Ajmalpshaik/Heron-AI/pull/1772) 2026-12-04 - [F] report-design-options v3: its empty negative can read empty (row 5b-2167)
- [#1773](https://github.com/Ajmalpshaik/Heron-AI/pull/1773) 2026-12-03 - [F9] Routing words: #1365 #1728 #1492 #1127 #1422 #956
- [#1777](https://github.com/Ajmalpshaik/Heron-AI/pull/1777) 2026-12-04 - [F] move-elements v9: a pinned element is reported, the rest still move (row 5b-2166)
- [#1781](https://github.com/Ajmalpshaik/Heron-AI/pull/1781) 2026-12-03 - [G5] #944: owed Revit looks for rows 179, 180, 5b-1351
- [#1782](https://github.com/Ajmalpshaik/Heron-AI/pull/1782) 2026-12-04 - [F6] create-room-elevations v3: refuse a point in no room, choose the view type (row 5b-2169)
- [#1783](https://github.com/Ajmalpshaik/Heron-AI/pull/1783) 2026-12-03 - [Parent] Combine #1776 #1778 #1779 #1780 (G1-G4: Revit looks owed for #932 #935 #945 #946 #948 #949)
  - carries [#1776](https://github.com/Ajmalpshaik/Heron-AI/pull/1776) - [G1] Rows of #932 and #935 sorted; CS6 negative case
  - carries [#1778](https://github.com/Ajmalpshaik/Heron-AI/pull/1778) - [G3] Revit looks for open link and level rows (#946, #948)
  - carries [#1779](https://github.com/Ajmalpshaik/Heron-AI/pull/1779) - [G4] #949: the Revit look each open rebar and material row owes
  - carries [#1780](https://github.com/Ajmalpshaik/Heron-AI/pull/1780) - [G2] #945 owed checks made runnable (DB14, Group PU)
- [#1785](https://github.com/Ajmalpshaik/Heron-AI/pull/1785) 2026-12-04 - [F7] batch-prove refuses a job whose values still read FILL IN (row 5b-2155)
- [#1786](https://github.com/Ajmalpshaik/Heron-AI/pull/1786) 2026-12-04 - [F8] HERON-FRG-UPD-008's contract declares STALE_APPROVAL (row 5b-2147)
- [#1787](https://github.com/Ajmalpshaik/Heron-AI/pull/1787) 2026-12-04 - [F] Delete Elements names its own dry run as the count to say yes to (row 5b-2136)
- [#1788](https://github.com/Ajmalpshaik/Heron-AI/pull/1788) 2026-12-04 - [F] generate-jobs: element lists come from the selection; find-nearest-elements takes one set (rows 5b-2149, 5b-2154)
- [#1789](https://github.com/Ajmalpshaik/Heron-AI/pull/1789) 2026-12-04 - [F] Sleeve size check reads a service's size by built-in parameters (row 5b-2162)
- [#1791](https://github.com/Ajmalpshaik/Heron-AI/pull/1791) 2026-12-04 - [F] "Delete the dimension in this family" reaches Delete Elements (row 5b-2163)
- [#1792](https://github.com/Ajmalpshaik/Heron-AI/pull/1792) 2026-12-04 - [F] An IFC someone sent is offered Link Files, not the IFC export - in part (row 5b-2161)
- [#1793](https://github.com/Ajmalpshaik/Heron-AI/pull/1793) 2026-12-04 - [F] Three of row 5b-2143's room sentences reach their owners (#1692)
- [#1794](https://github.com/Ajmalpshaik/Heron-AI/pull/1794) 2026-12-04 - [F] "Replace these with another family" reaches Change Element Type, so GC2 names the replace method (row 5b-2170, #1784)
- [#1795](https://github.com/Ajmalpshaik/Heron-AI/pull/1795) 2026-12-04 - [F3] Opening proposals size a conduit from its outside diameter, as the sleeve check does (row 5b-2171, #1790)
- [#1796](https://github.com/Ajmalpshaik/Heron-AI/pull/1796) 2026-12-04 - [F3] Flex Family tries a Duct Size or Pipe Size parameter as a length (row 5b-2160, #1746)
- [#1798](https://github.com/Ajmalpshaik/Heron-AI/pull/1798) 2026-12-04 - [H4] revit_annotation counts room, space and area tags
- [#1799](https://github.com/Ajmalpshaik/Heron-AI/pull/1799) 2026-12-04 - [H3] Routing words: #1719, #1698
- [#1802](https://github.com/Ajmalpshaik/Heron-AI/pull/1802) 2026-12-04 - [H2] Connector roles v9: a pipe connector's Loss Coefficient (5b-2157)
- [#1803](https://github.com/Ajmalpshaik/Heron-AI/pull/1803) 2026-12-04 - [H1] Damper on joined ducts: leave alone a duct it cannot split
- [#1806](https://github.com/Ajmalpshaik/Heron-AI/pull/1806) 2026-12-04 - [I9] Row 5b-2158: the Revit look owed before the delete-count fix (QW6)
- [#1807](https://github.com/Ajmalpshaik/Heron-AI/pull/1807) 2026-12-04 - [I10] #1005 WN-8 and WN-10: A11 re-aimed, approvals already held
- [#1809](https://github.com/Ajmalpshaik/Heron-AI/pull/1809) 2026-12-04 - [I7] Job methods #960: builders-work GUID gap, PF negative cases
- [#1810](https://github.com/Ajmalpshaik/Heron-AI/pull/1810) 2026-12-04 - [I3] Tidy: job file onto the merged card, two notes
- [#1811](https://github.com/Ajmalpshaik/Heron-AI/pull/1811) 2026-12-04 - [I2] Owed work held by open issues again (row 5b-2156)
- [#1812](https://github.com/Ajmalpshaik/Heron-AI/pull/1812) 2026-12-04 - [I6] Skills: catalogue 'ready' key and row 132; rows 137/140/142/150 already done
- [#1813](https://github.com/Ajmalpshaik/Heron-AI/pull/1813) 2026-12-04 - [I8] Binder keeps the selection over a loaded family; owed looks for #933
- [#1814](https://github.com/Ajmalpshaik/Heron-AI/pull/1814) 2026-12-04 - [L1204] Open a file (ACTIVATE_DOCUMENT v4) proven on Revit 2020 and 2024
- [#1816](https://github.com/Ajmalpshaik/Heron-AI/pull/1816) 2026-12-04 - [I4] #950 merge leftovers: retired names gated, Revit checks and routing handed on
- [#1817](https://github.com/Ajmalpshaik/Heron-AI/pull/1817) 2026-12-04 - Row 5b-2175: the refused --apply hint sends an EXECUTE card to --write (#1815)
- [#1818](https://github.com/Ajmalpshaik/Heron-AI/pull/1818) 2026-12-04 - [I1] Retire four emptied work notes (row 5b-2146, in part)
- [#1820](https://github.com/Ajmalpshaik/Heron-AI/pull/1820) 2026-12-04 - [J1] 'Which unit serves these grilles' reaches the connection trace (row 5b-2172, in part)
- [#1821](https://github.com/Ajmalpshaik/Heron-AI/pull/1821) 2026-12-04 - [I5] CAD layer line ends on a read; owner questions for 5b-1937 and 5b-1946
- [#1823](https://github.com/Ajmalpshaik/Heron-AI/pull/1823) 2026-12-04 - [J2] A family connector's loss method question reaches the read (5b-2173)
- [#1825](https://github.com/Ajmalpshaik/Heron-AI/pull/1825) 2026-12-04 - [K1] Retire the last three emptied work notes (row 5b-2146)
- [#1830](https://github.com/Ajmalpshaik/Heron-AI/pull/1830) 2026-12-04 - [J3] Connector pressure drop question reaches a read; loss method to the owner (5b-2176)
- [#1831](https://github.com/Ajmalpshaik/Heron-AI/pull/1831) 2026-12-04 - [K2] Spec pages say heron_split.py was retired by D-198 (row 5b-2177)
- [#1833](https://github.com/Ajmalpshaik/Heron-AI/pull/1833) 2026-12-04 - [L1] Evolution names no retired agent as owner (row 5b-2180)
- [#1835](https://github.com/Ajmalpshaik/Heron-AI/pull/1835) 2026-12-04 - [F] CAD layer list tool back to DRAFT: main held a proof of its old code (row 5b-2182)
- [#1837](https://github.com/Ajmalpshaik/Heron-AI/pull/1837) 2026-12-04 - [L2] Family connector Pressure Drop and Loss Coefficient read
</details>

---

## v0.4.0 - 2026-12-01

**The release that proves more tools than it sets back, gives a chat Heron's job methods step by step,
and makes Heron's chat side a Claude Code plugin.** 150 pull requests were merged between the v0.3.0
tag and this release's own pull request (`git log --first-parent v0.3.0..` lists them) - every one is
listed at the end of this section.

### More tools usable in a chat

- **62 tools went from DRAFT to PROVEN**, each proved against a real Revit model and signed by the owner
  or on his word, on Revit 2020 and Revit 2024 ([#1274](https://github.com/Ajmalpshaik/Heron-AI/pull/1274), [#1275](https://github.com/Ajmalpshaik/Heron-AI/pull/1275), [#1324](https://github.com/Ajmalpshaik/Heron-AI/pull/1324),
  [#1335](https://github.com/Ajmalpshaik/Heron-AI/pull/1335), [#1361](https://github.com/Ajmalpshaik/Heron-AI/pull/1361), [#1385](https://github.com/Ajmalpshaik/Heron-AI/pull/1385), [#1431](https://github.com/Ajmalpshaik/Heron-AI/pull/1431),
  [#1450](https://github.com/Ajmalpshaik/Heron-AI/pull/1450), [#1481](https://github.com/Ajmalpshaik/Heron-AI/pull/1481), and fixes proved in their own pull request: [#1273](https://github.com/Ajmalpshaik/Heron-AI/pull/1273),
  [#1436](https://github.com/Ajmalpshaik/Heron-AI/pull/1436), [#1437](https://github.com/Ajmalpshaik/Heron-AI/pull/1437), [#1470](https://github.com/Ajmalpshaik/Heron-AI/pull/1470)). **9 went back from PROVEN to DRAFT** because their code
  was changed - fixed or widened - and changed code is proved again before a chat may use it to change a
  model (D-30).
- **At this tag: 538 PROVEN, 79 DRAFT, 137 retired** (v0.3.0: 482, 129, 135). Every PROVEN tool's proof
  still matches its code, so all 538 are usable in a chat; of the 79 DRAFT, 26 only read or only change
  what is shown and still run, saying DRAFT, and 53 are refused until proved (v0.3.0: 36 and 93) - the
  [Revit tool catalogue](docs/guide/revit-tool-catalogue.md) marks each one.
- **Proved on which Revit:** 311 tools carry a standing proof on Revit 2020, 235 on Revit 2024, and 1 on
  Revit 2026 (v0.3.0: 259, 231, 1). None is proved on 2021, 2022, 2023, 2025 or 2027.

### New for a modeller

- **Job methods, one stage at a time.** For a job of several steps - building a family, laying out
  terminals, setting up a model - `heron_method` gives the steps in order, what must be true first and
  the tool for each step, and serves a long method summary-first, then stage by stage
  ([#1508](https://github.com/Ajmalpshaik/Heron-AI/pull/1508), [#1529](https://github.com/Ajmalpshaik/Heron-AI/pull/1529), [#1533](https://github.com/Ajmalpshaik/Heron-AI/pull/1533)). The family methods follow the
  owner's own family standard ([#1503](https://github.com/Ajmalpshaik/Heron-AI/pull/1503), [#1535](https://github.com/Ajmalpshaik/Heron-AI/pull/1535), [#1536](https://github.com/Ajmalpshaik/Heron-AI/pull/1536)),
  and MEP, building, drawing and model-health jobs have methods too
  ([#1537](https://github.com/Ajmalpshaik/Heron-AI/pull/1537), [#1538](https://github.com/Ajmalpshaik/Heron-AI/pull/1538), [#1539](https://github.com/Ajmalpshaik/Heron-AI/pull/1539), [#1540](https://github.com/Ajmalpshaik/Heron-AI/pull/1540)), with
  scan-to-BIM from a linked point cloud ([#1398](https://github.com/Ajmalpshaik/Heron-AI/pull/1398)).
- **Slash commands for common jobs** in a Claude chat with Heron ([#1522](https://github.com/Ajmalpshaik/Heron-AI/pull/1522), [#1534](https://github.com/Ajmalpshaik/Heron-AI/pull/1534)).
- **Heron's chat side as a Claude Code plugin** ([D-210](docs/decisions/D-210.md)) - the chat side,
  its job methods as plugin skills and its slash commands, in one versioned package
  ([#1507](https://github.com/Ajmalpshaik/Heron-AI/pull/1507), [#1520](https://github.com/Ajmalpshaik/Heron-AI/pull/1520), [#1525](https://github.com/Ajmalpshaik/Heron-AI/pull/1525), [#1532](https://github.com/Ajmalpshaik/Heron-AI/pull/1532)). It is
  published from a `plugin-release` branch of this repository by
  [`plugin-release.yml`](.github/workflows/plugin-release.yml) when a release is published
  ([#1527](https://github.com/Ajmalpshaik/Heron-AI/pull/1527), [D-212](docs/decisions/D-212.md), still
  **Proposed**). **This is the first release that can fill that branch**, so the plugin has never been
  installed from GitHub or on Windows ([Group RG](docs/needs-checking/group-rg.md), issue
  [#1531](https://github.com/Ajmalpshaik/Heron-AI/issues/1531)). The Revit add-in still comes only from
  the Setup, and the plugin is **not** for a PC where the Setup's *Add Heron to Claude Code* tick already
  added Heron - both would start.
- **New tools, all DRAFT until proved:** candidate levels from a linked point cloud
  ([#1400](https://github.com/Ajmalpshaik/Heron-AI/pull/1400), not run in Revit), walls attached to a roof
  ([#1331](https://github.com/Ajmalpshaik/Heron-AI/pull/1331)), how far a roof reaches
  ([#1364](https://github.com/Ajmalpshaik/Heron-AI/pull/1364)) and curtain-panel flatness
  ([#1321](https://github.com/Ajmalpshaik/Heron-AI/pull/1321)). **Four new facade tools are new and
  proved:** curtain grid segments, moving a curtain grid line, mullion joins
  ([#1321](https://github.com/Ajmalpshaik/Heron-AI/pull/1321)) and a curtain wall type's Automatically Embed
  ([#1350](https://github.com/Ajmalpshaik/Heron-AI/pull/1350)), all signed in [#1481](https://github.com/Ajmalpshaik/Heron-AI/pull/1481).
- **Two jobs, one tool each:** one clearance tool, every pipe through a sleeve, openings round insulation
  ([#1456](https://github.com/Ajmalpshaik/Heron-AI/pull/1456)); and levels and grids checked against a link
  inside the level report ([#1465](https://github.com/Ajmalpshaik/Heron-AI/pull/1465)). The two tools they
  replace are retired.
- **Temporary hide in the active view** (Revit's HH) ([#1358](https://github.com/Ajmalpshaik/Heron-AI/pull/1358)).
- **A privacy page for office IT** - what stays on the PC, every connection Heron makes, and where it
  keeps files ([#1489](https://github.com/Ajmalpshaik/Heron-AI/pull/1489), [docs/guide/privacy.md](docs/guide/privacy.md)).

### Fixed from field reports

- **Family tools repaired after real family builds** - an AHU on Revit 2020 among them: forms, arrays,
  formulas, connectors, parameters, Number of Poles in family types
  ([#1292](https://github.com/Ajmalpshaik/Heron-AI/pull/1292), [#1298](https://github.com/Ajmalpshaik/Heron-AI/pull/1298), [#1326](https://github.com/Ajmalpshaik/Heron-AI/pull/1326),
  [#1334](https://github.com/Ajmalpshaik/Heron-AI/pull/1334), [#1375](https://github.com/Ajmalpshaik/Heron-AI/pull/1375), [#1384](https://github.com/Ajmalpshaik/Heron-AI/pull/1384), [#1391](https://github.com/Ajmalpshaik/Heron-AI/pull/1391),
  [#1436](https://github.com/Ajmalpshaik/Heron-AI/pull/1436), [#1437](https://github.com/Ajmalpshaik/Heron-AI/pull/1437), [#1569](https://github.com/Ajmalpshaik/Heron-AI/pull/1569)).
- **Deleting is checked twice:** a kept delete names what went, a count the modeller's yes named is
  checked before anything goes, and that stop is a refusal, not a crash
  ([#1287](https://github.com/Ajmalpshaik/Heron-AI/pull/1287), [#1442](https://github.com/Ajmalpshaik/Heron-AI/pull/1442), [#1470](https://github.com/Ajmalpshaik/Heron-AI/pull/1470)).
- **Moving, loading, types, sheets and names:** move a family's own forms, and a zero move is refused
  ([#1419](https://github.com/Ajmalpshaik/Heron-AI/pull/1419), [#1487](https://github.com/Ajmalpshaik/Heron-AI/pull/1487)); loading a family compares
  materials properly ([#1286](https://github.com/Ajmalpshaik/Heron-AI/pull/1286)); every element a type change
  refuses says why ([#1329](https://github.com/Ajmalpshaik/Heron-AI/pull/1329)); the sheet copy job takes a bad
  copy back ([#1472](https://github.com/Ajmalpshaik/Heron-AI/pull/1472)); a sheet found by its number
  ([#1340](https://github.com/Ajmalpshaik/Heron-AI/pull/1340)); one name rule across tools, `*` wildcards, and
  grids and levels skip a taken name ([D-207](docs/decisions/D-207.md), [#1458](https://github.com/Ajmalpshaik/Heron-AI/pull/1458)).
- **Reports and checks:** two measuring tools take two selected elements or two typed ids
  ([#1454](https://github.com/Ajmalpshaik/Heron-AI/pull/1454)); the dependency report counts dimensions in other
  views ([#1429](https://github.com/Ajmalpshaik/Heron-AI/pull/1429)); curtain systems read face by face
  ([#1430](https://github.com/Ajmalpshaik/Heron-AI/pull/1430)); four reports can come back empty, so a proof can
  show their negative case ([#1485](https://github.com/Ajmalpshaik/Heron-AI/pull/1485)).
- **"Unsaved" right after a save** is Revit's flag, and the refusal now names the file's time
  ([#1294](https://github.com/Ajmalpshaik/Heron-AI/pull/1294)); Heron's command lines print on a Windows console
  without crashing ([#1406](https://github.com/Ajmalpshaik/Heron-AI/pull/1406), [#1421](https://github.com/Ajmalpshaik/Heron-AI/pull/1421)).

### Safer and clearer in Revit

- **Ask to Delete** - a switch in Settings, on at every Revit start. Turned off (it asks first), Revit's
  Delete box and a DRAFT tool's Keep or Discard are not shown, and the chat asks in words instead ([D-197](docs/decisions/D-197.md),
  [#1277](https://github.com/Ajmalpshaik/Heron-AI/pull/1277)); a Delete box closed unanswered, or one that closed
  by itself, is said as such, never as the modeller's choice
  ([#1310](https://github.com/Ajmalpshaik/Heron-AI/pull/1310), [#1433](https://github.com/Ajmalpshaik/Heron-AI/pull/1433)).
- **The Changes switch cannot be missed:** its *Turn Changes on?* question opens in front of Settings, and
  Settings says when a press changed nothing ([#1369](https://github.com/Ajmalpshaik/Heron-AI/pull/1369)).
- **Every chat gets the modeller's scope in plain words** - their selection or the active view, only what
  was asked, the model kept whole - and the Constitution's Articles 9 and 12c are in Revit words
  ([D-211](docs/decisions/D-211.md), [#1519](https://github.com/Ajmalpshaik/Heron-AI/pull/1519), [#1524](https://github.com/Ajmalpshaik/Heron-AI/pull/1524)).
  Those rules fit what Claude Code delivers to a chat ([#1500](https://github.com/Ajmalpshaik/Heron-AI/pull/1500)), and
  `heron-ready` checks for a Claude Code new enough to give a chat all of them
  ([#1509](https://github.com/Ajmalpshaik/Heron-AI/pull/1509)).
- **Releasing a model from the command line frees this chat's holds on it**
  ([#1284](https://github.com/Ajmalpshaik/Heron-AI/pull/1284)).
- **No office's name is built into Heron** - neutral examples, no default prefix ([#1468](https://github.com/Ajmalpshaik/Heron-AI/pull/1468)).

### Asking in your own words

- **One search, built in, the same on every PC.** The re-ranker and the trained search model are removed
  ([D-201](docs/decisions/D-201.md), [D-203](docs/decisions/D-203.md), [#1411](https://github.com/Ajmalpshaik/Heron-AI/pull/1411),
  [#1449](https://github.com/Ajmalpshaik/Heron-AI/pull/1449)); the built-in search was tuned by measurement
  ([#1459](https://github.com/Ajmalpshaik/Heron-AI/pull/1459)). A PC that had either can delete its files -
  [What to install](docs/WHAT-TO-INSTALL.md) says which.
- **More requests reach the right tool:** card wording from the owner's tool-finding tests
  ([#1313](https://github.com/Ajmalpshaik/Heron-AI/pull/1313), [#1424](https://github.com/Ajmalpshaik/Heron-AI/pull/1424), [#1471](https://github.com/Ajmalpshaik/Heron-AI/pull/1471), [#1502](https://github.com/Ajmalpshaik/Heron-AI/pull/1502));
  a chat is told to tidy the modeller's words - typos, short forms - before it looks a tool up
  ([#1501](https://github.com/Ajmalpshaik/Heron-AI/pull/1501)); every Heron tool has a title and says whether it reads or writes ([#1446](https://github.com/Ajmalpshaik/Heron-AI/pull/1446)).

### Under the hood

- **Idle code retired:** agents and modules nothing in Heron called, and their code removed
  ([D-198](docs/decisions/D-198.md), [D-199](docs/decisions/D-199.md), [D-200](docs/decisions/D-200.md),
  [#1368](https://github.com/Ajmalpshaik/Heron-AI/pull/1368), [#1374](https://github.com/Ajmalpshaik/Heron-AI/pull/1374), [#1386](https://github.com/Ajmalpshaik/Heron-AI/pull/1386)); the usage
  counter removed on the owner's word ([D-205](docs/decisions/D-205.md), [#1464](https://github.com/Ajmalpshaik/Heron-AI/pull/1464)); the
  MCP server split into topic modules ([#1389](https://github.com/Ajmalpshaik/Heron-AI/pull/1389)).
- **An owner's yes links where it can be read**, and a gate refuses a decision that does not
  ([D-206](docs/decisions/D-206.md), [#1448](https://github.com/Ajmalpshaik/Heron-AI/pull/1448)).
- **`heron-project.zip` carries CHANGELOG, LICENSE, NOTICE, DISCLAIMER and SECURITY**
  ([#1270](https://github.com/Ajmalpshaik/Heron-AI/pull/1270)).
- **The version is 0.4.0** in `Directory.Build.props`, the bridge client and
  `platform/heron-products.json` - whose `manifestVersion` is also the plugin's version.

### Still owed

- **Not signed.** No code-signing certificate yet; the Setup's name says `unsigned` ([D-173](docs/decisions/D-173.md), [D-190](docs/decisions/D-190.md)).
- **No published Setup's own build has been seen loading in a Revit.** v0.3.0's Setup was checked file
  by file and not installed into one (check OA13 in [Group OA](docs/needs-checking/group-oa.md)); the
  one Setup build seen loading is an earlier build of 2026-11-16, in Revit 2020 (OA5). The v0.4.0 release
  notes say what was run with its Setup. Heron's add-in, deployed from a build, ran in Revit 2020 and
  2024 for every proof above.
- **Revit 2021, 2022, 2023 and 2025 have never been run.** On 2026 and 2027 Heron is built and was
  installed by v0.2.0's Setup, with one tool proved on 2026 and none on 2027.
- **Ask to Delete ([D-197](docs/decisions/D-197.md)) is recorded as built, not yet run in Revit.**
- **The plugin:** never installed from GitHub or on Windows (Group RG); [D-212](docs/decisions/D-212.md)
  is Proposed; auto-update stays off until the owner answers it; and the plugin carries the same client
  id as the Setup's Claude Code entry, which [Q-100](docs/open-questions/tier-3.md) asks to make neutral
  (issue [#1488](https://github.com/Ajmalpshaik/Heron-AI/issues/1488)).

<details>
<summary>Every pull request merged between v0.3.0 and this release (150)</summary>

- [#1268](https://github.com/Ajmalpshaik/Heron-AI/pull/1268) 2026-11-22 - Rows for two findings from the v0.3.0 release
- [#1269](https://github.com/Ajmalpshaik/Heron-AI/pull/1269) 2026-11-22 - v0.3.0 verification: the Setup's build has still not loaded in a Revit (OA13)
- [#1270](https://github.com/Ajmalpshaik/Heron-AI/pull/1270) 2026-11-22 - heron-project.zip carries CHANGELOG, LICENSE, NOTICE, DISCLAIMER and SECURITY (5b-1988)
- [#1273](https://github.com/Ajmalpshaik/Heron-AI/pull/1273) 2026-11-23 - Folded pattern panel: tip point off a point's plane, Offset linked to Tip Depth (Group PQ)
- [#1274](https://github.com/Ajmalpshaik/Heron-AI/pull/1274) 2026-11-23 - PLACE_FAMILY_INSTANCES v8: proved on Revit 2020, signed
- [#1275](https://github.com/Ajmalpshaik/Heron-AI/pull/1275) 2026-11-23 - Prove and sign eight family and placement tools on Revit 2020
- [#1277](https://github.com/Ajmalpshaik/Heron-AI/pull/1277) 2026-11-23 - Ask to Delete: owner switch that stops Revit's Delete box and a DRAFT's Keep or Discard (D-197)
- [#1281](https://github.com/Ajmalpshaik/Heron-AI/pull/1281) 2026-11-23 - Rows 5b-1991 and 5b-1992: Keep boxes read as Discard, Delete box closed unanswered
- [#1284](https://github.com/Ajmalpshaik/Heron-AI/pull/1284) 2026-11-23 - Row 5b-1993: command-line release frees this conversation's model holds
- [#1286](https://github.com/Ajmalpshaik/Heron-AI/pull/1286) 2026-11-23 - LOAD_FAMILY v4: compare project materials by element id, not name (row 5b-1995)
- [#1287](https://github.com/Ajmalpshaik/Heron-AI/pull/1287) 2026-11-23 - DELETE_ELEMENTS v3: a kept delete names what went, read before it went (row 5b-1996)
- [#1288](https://github.com/Ajmalpshaik/Heron-AI/pull/1288) 2026-11-23 - Row 5b-1994: a quoted value in a name=value; list keeps its semicolon
- [#1292](https://github.com/Ajmalpshaik/Heron-AI/pull/1292) 2026-11-23 - ARRAY_FAMILY_FORMS v6: refuse a form already in an array or group, instead of throwing
- [#1293](https://github.com/Ajmalpshaik/Heron-AI/pull/1293) 2026-11-23 - Replace-family method and SELECT_BY_PARAMETER_VALUE card: name at least one category (row 5b-1997)
- [#1294](https://github.com/Ajmalpshaik/Heron-AI/pull/1294) 2026-11-23 - "Unsaved" right after a save is Revit's flag, not Heron's: the refusal now names the file's time (row 5b-1999, Group PV)
- [#1298](https://github.com/Ajmalpshaik/Heron-AI/pull/1298) 2026-11-23 - Give EXTRUDE_BETWEEN_PLANES's box id, read SET_FAMILY_FORMULA's Integer and Yes/No values back
- [#1299](https://github.com/Ajmalpshaik/Heron-AI/pull/1299) 2026-11-23 - [S3] Tooling tidy-ups and docstrings
- [#1301](https://github.com/Ajmalpshaik/Heron-AI/pull/1301) 2026-11-24 - Row 5b-2002: ARRAY_FAMILY_FORMS said PROVEN over unproven version 6 (fixed on main by #1302)
- [#1302](https://github.com/Ajmalpshaik/Heron-AI/pull/1302) 2026-11-23 - [S3] ARRAY_FAMILY_FORMS v6 back to DRAFT - main's check-routing red
- [#1304](https://github.com/Ajmalpshaik/Heron-AI/pull/1304) 2026-11-23 - [S1] Batch-prove and job-generator fixes
- [#1309](https://github.com/Ajmalpshaik/Heron-AI/pull/1309) 2026-11-23 - [S4] Checklist rows and negatives that cannot run
- [#1310](https://github.com/Ajmalpshaik/Heron-AI/pull/1310) 2026-11-24 - Row 5b-1991, part: only a pressed Discard is called the modeller's choice
- [#1313](https://github.com/Ajmalpshaik/Heron-AI/pull/1313) 2026-11-23 - [S2] Routing misses
- [#1314](https://github.com/Ajmalpshaik/Heron-AI/pull/1314) 2026-11-23 - [S6] Cloud-doable rows from the umbrella fix issues
- [#1315](https://github.com/Ajmalpshaik/Heron-AI/pull/1315) 2026-11-23 - [S5] C# refusals: divide-surface pattern, pipe segment sizes
- [#1317](https://github.com/Ajmalpshaik/Heron-AI/pull/1317) 2026-11-23 - [S7] Carried-value request mark (row 5b-1743)
- [#1318](https://github.com/Ajmalpshaik/Heron-AI/pull/1318) 2026-11-24 - Row 5b-1996: link row 5b-1990, which is on main now
- [#1319](https://github.com/Ajmalpshaik/Heron-AI/pull/1319) 2026-11-24 - ARRAY_FAMILY_FORMS v6: say version 5 was PROVEN, now that #1275 is on main (wording only)
- [#1321](https://github.com/Ajmalpshaik/Heron-AI/pull/1321) 2026-11-24 - [S9] Facade tools (WN-11)
- [#1324](https://github.com/Ajmalpshaik/Heron-AI/pull/1324) 2026-11-24 - Prove and sign EXTRUDE_BETWEEN_PLANES v2, SET_FAMILY_FORMULA v2, ARRAY_FAMILY_FORMS v6 on Revit 2020
- [#1326](https://github.com/Ajmalpshaik/Heron-AI/pull/1326) 2026-11-24 - SET_FAMILY_FORMULA v3: Revit's formula refusal comes back as refused, not thrown
- [#1329](https://github.com/Ajmalpshaik/Heron-AI/pull/1329) 2026-11-24 - CHANGE_ELEMENT_TYPE v3: every refused element says why (row 5b-2011)
- [#1331](https://github.com/Ajmalpshaik/Heron-AI/pull/1331) 2026-11-24 - [S10] Read card: walls attached to a roof
- [#1334](https://github.com/Ajmalpshaik/Heron-AI/pull/1334) 2026-11-24 - LINK_FAMILY_PARAMETER v7: accept a plain element id in forms
- [#1335](https://github.com/Ajmalpshaik/Heron-AI/pull/1335) 2026-11-24 - Prove and sign COPY_VIEW_FILTERS v3 on Revit 2020
- [#1340](https://github.com/Ajmalpshaik/Heron-AI/pull/1340) 2026-11-24 - Rows 5b-2015/2016/2017: a sheet by its number, a doubled parameter by its second name, a refused value never thrown
- [#1341](https://github.com/Ajmalpshaik/Heron-AI/pull/1341) 2026-11-24 - Row 5b-2002: version 6 is proved by #1324; the row is FIXED
- [#1347](https://github.com/Ajmalpshaik/Heron-AI/pull/1347) 2026-11-24 - [S11] WN-7 batch 1: dropped-count markers
- [#1348](https://github.com/Ajmalpshaik/Heron-AI/pull/1348) 2026-11-24 - Rows 5b-2018 to 5b-2022: five findings from the Tower 171 sessions, each with its issue; 5b-1484 seen again
- [#1350](https://github.com/Ajmalpshaik/Heron-AI/pull/1350) 2026-11-24 - [S12] Curtain wall type report reads Automatically Embed; embed write lands
- [#1352](https://github.com/Ajmalpshaik/Heron-AI/pull/1352) 2026-11-24 - Docs clean-up: one-page HANDOVER, one research note, finished archive rows removed
- [#1354](https://github.com/Ajmalpshaik/Heron-AI/pull/1354) 2026-11-24 - Job files: ten STALE cards re-run on Revit 2024 (2026-11-24) - five wait for your signature
- [#1355](https://github.com/Ajmalpshaik/Heron-AI/pull/1355) 2026-11-24 - [S13] Retire the agent-build-order work note (#1225)
- [#1358](https://github.com/Ajmalpshaik/Heron-AI/pull/1358) 2026-11-24 - Row 5b-2024: temporary HIDE in the active view (Revit's HH), and a form's long id
- [#1359](https://github.com/Ajmalpshaik/Heron-AI/pull/1359) 2026-11-26 - Rows 5b-2025/2026: move-annotation's stale selection and model elements (issues #933, #917)
- [#1361](https://github.com/Ajmalpshaik/Heron-AI/pull/1361) 2026-11-24 - Prove and sign LINK_FAMILY_PARAMETER v7 (Revit 2020)
- [#1362](https://github.com/Ajmalpshaik/Heron-AI/pull/1362) 2026-11-26 - Row 5b-2027: Level read and Level export disagree on the same elements (#1360)
- [#1364](https://github.com/Ajmalpshaik/Heron-AI/pull/1364) 2026-11-24 - [S14] Duct offset and roof reach: decided and routed
- [#1367](https://github.com/Ajmalpshaik/Heron-AI/pull/1367) 2026-11-24 - [S16] Curtain system on chosen mass faces, never doubled
- [#1368](https://github.com/Ajmalpshaik/Heron-AI/pull/1368) 2026-11-24 - Retire 78 agents nothing in Heron called, and remove their code (D-198)
- [#1369](https://github.com/Ajmalpshaik/Heron-AI/pull/1369) 2026-11-24 - [S15] Changes switch cannot be missed; loft names why it failed
- [#1374](https://github.com/Ajmalpshaik/Heron-AI/pull/1374) 2026-11-24 - Retire 14 more idle agents and remove their code (D-199)
- [#1375](https://github.com/Ajmalpshaik/Heron-AI/pull/1375) 2026-11-24 - Rows 5b-2029 and 5b-2030: Number of Poles written in family types; Shared needs a group
- [#1383](https://github.com/Ajmalpshaik/Heron-AI/pull/1383) 2026-11-24 - [S11] WN-7 batch 2: dropped-count markers
- [#1384](https://github.com/Ajmalpshaik/Heron-AI/pull/1384) 2026-11-24 - Three family tools fixed after an AHU family build on Revit 2020 (rows 5b-2031 to 5b-2034)
- [#1385](https://github.com/Ajmalpshaik/Heron-AI/pull/1385) 2026-11-26 - Night 2026-11-24: cards proved on Revit 2024 and signed on the owner's word
- [#1386](https://github.com/Ajmalpshaik/Heron-AI/pull/1386) 2026-11-24 - [S1] Retire idle modules nothing calls (D-200)
- [#1389](https://github.com/Ajmalpshaik/Heron-AI/pull/1389) 2026-11-24 - [S3] Split heron_mcp_server.py into topic modules
- [#1391](https://github.com/Ajmalpshaik/Heron-AI/pull/1391) 2026-11-26 - SET_FAMILY_FORMULA v4: formulaSet count so the set path can be signed
- [#1392](https://github.com/Ajmalpshaik/Heron-AI/pull/1392) 2026-11-26 - Row 5b-2037: ASSIGN_LOCATION_DATA success summary moves from refused to findings
- [#1395](https://github.com/Ajmalpshaik/Heron-AI/pull/1395) 2026-11-24 - [S4] new-agent refuses retired and deferred rows; record typed-path suites
- [#1396](https://github.com/Ajmalpshaik/Heron-AI/pull/1396) 2026-11-24 - [S2] Shorten DECISIONS.md and NEEDS-CHECKING.md to index pages
- [#1397](https://github.com/Ajmalpshaik/Heron-AI/pull/1397) 2026-11-24 - Session note for 2026-11-24: docs cut and idle agents retired
- [#1398](https://github.com/Ajmalpshaik/Heron-AI/pull/1398) 2026-11-26 - Add a scan-to-bim method: link a point cloud, read it in sections and slices, build to it
- [#1400](https://github.com/Ajmalpshaik/Heron-AI/pull/1400) 2026-11-26 - PROPOSE_LEVELS_FROM_POINT_CLOUD: candidate levels from a linked point cloud (DRAFT, NOT RUN in Revit)
- [#1406](https://github.com/Ajmalpshaik/Heron-AI/pull/1406) 2026-11-26 - heron_validate.py prints safely on a cp1252 console (row 5b-2040)
- [#1407](https://github.com/Ajmalpshaik/Heron-AI/pull/1407) 2026-11-26 - ASSIGN_LOCATION_DATA back to DRAFT: version 4 code, version 3 proof
- [#1408](https://github.com/Ajmalpshaik/Heron-AI/pull/1408) 2026-11-26 - [S5] Suites read the server through server_text() (#1394)
- [#1409](https://github.com/Ajmalpshaik/Heron-AI/pull/1409) 2026-11-26 - Group ON: owed check ON12 for ASSIGN_LOCATION_DATA version 4
- [#1411](https://github.com/Ajmalpshaik/Heron-AI/pull/1411) 2026-11-26 - [S1] Remove the cross-encoder re-ranker, keep model2vec
- [#1414](https://github.com/Ajmalpshaik/Heron-AI/pull/1414) 2026-11-26 - Row 5b-2035: SELECT_BY_MATERIAL and SET_ELEMENT_MATERIAL name LINK_FAMILY_PARAMETER
- [#1417](https://github.com/Ajmalpshaik/Heron-AI/pull/1417) 2026-11-26 - [S8] Remove resign-machine-proofs; fold archive-handover's live helpers into archive-fragment-issues
- [#1418](https://github.com/Ajmalpshaik/Heron-AI/pull/1418) 2026-11-26 - CREATE_LINE_STYLE: colour, weight and patternName may be left out (row 5b-2047)
- [#1419](https://github.com/Ajmalpshaik/Heron-AI/pull/1419) 2026-11-26 - MOVE_ELEMENTS v4: move a family's own forms, and route move requests to it (rows 5b-2046, 5b-2048)
- [#1420](https://github.com/Ajmalpshaik/Heron-AI/pull/1420) 2026-11-26 - [W1-A] Close out fixes already done on main
- [#1421](https://github.com/Ajmalpshaik/Heron-AI/pull/1421) 2026-11-26 - Command lines print safely on a cp1252 console (#1402-#1405); 14 code-fixed rows marked FIXED
- [#1423](https://github.com/Ajmalpshaik/Heron-AI/pull/1423) 2026-11-26 - [W1-B] Three cards' negatives can come back empty (#1242)
- [#1424](https://github.com/Ajmalpshaik/Heron-AI/pull/1424) 2026-11-26 - [S3] Card wording so more questions reach the right tool
- [#1425](https://github.com/Ajmalpshaik/Heron-AI/pull/1425) 2026-11-26 - [S4] README: modellers install with Setup, the repository is for developers
- [#1426](https://github.com/Ajmalpshaik/Heron-AI/pull/1426) 2026-11-26 - [S5] Owed routing checks ask for the model, not the removed re-ranker (row 5b-2045)
- [#1429](https://github.com/Ajmalpshaik/Heron-AI/pull/1429) 2026-11-26 - [F3] The dependency report counts dimensions in other views (#1278)
- [#1430](https://github.com/Ajmalpshaik/Heron-AI/pull/1430) 2026-11-26 - Curtain report reads curtain systems face by face (row 5b-2028, #1365) - DRAFT, Group QU owed
- [#1431](https://github.com/Ajmalpshaik/Heron-AI/pull/1431) 2026-11-26 - Revit 2020 runs 2026-11-26: six tools signed PROVEN, groups PT/PX/PY/QP/QI written up, 2 defects
- [#1433](https://github.com/Ajmalpshaik/Heron-AI/pull/1433) 2026-11-26 - Delete box announced on a dry run; a box that closed by itself says TIMED OUT (#1280)
- [#1436](https://github.com/Ajmalpshaik/Heron-AI/pull/1436) 2026-11-26 - set-family-type-values v7: a quoted text value keeps its spaces (row 5b-2050, #1285)
- [#1437](https://github.com/Ajmalpshaik/Heron-AI/pull/1437) 2026-11-26 - ADD_FAMILY_CONNECTOR v9: a port that will not fit is refused, not thrown (row 5b-2051)
- [#1438](https://github.com/Ajmalpshaik/Heron-AI/pull/1438) 2026-11-26 - Owner's answer on #954: six question rows closed as covered by D-128
- [#1439](https://github.com/Ajmalpshaik/Heron-AI/pull/1439) 2026-11-26 - Owner's answers 2026-11-26: View 1, sheet copies, two proof questions (D-204)
- [#1441](https://github.com/Ajmalpshaik/Heron-AI/pull/1441) 2026-11-26 - [S7b] A question's near-tie goes to the read tool - no safe margin, nothing built (D-209 rejected)
- [#1442](https://github.com/Ajmalpshaik/Heron-AI/pull/1442) 2026-11-26 - DELETE_ELEMENTS v4: a count the yes named is checked before anything goes (#1278)
- [#1446](https://github.com/Ajmalpshaik/Heron-AI/pull/1446) 2026-11-26 - [S2] Tool titles and read/write hints on every Heron tool
- [#1447](https://github.com/Ajmalpshaik/Heron-AI/pull/1447) 2026-11-26 - [S7a] Short-form expansion measured: no gain, nothing built
- [#1448](https://github.com/Ajmalpshaik/Heron-AI/pull/1448) 2026-11-26 - D-206: an owner's yes links where it can be read, and a CI gate refuses one that does not (#1262 items 2-3, row 5b-1986)
- [#1449](https://github.com/Ajmalpshaik/Heron-AI/pull/1449) 2026-11-26 - [S6] Remove model2vec: one lexical search for every modeller
- [#1450](https://github.com/Ajmalpshaik/Heron-AI/pull/1450) 2026-11-26 - Revit 2020 runs 2026-11-26 (batch 2): groups QS, QE, PJ; row 5b-2054 (2 drafts to sign)
- [#1451](https://github.com/Ajmalpshaik/Heron-AI/pull/1451) 2026-11-26 - CREATE_FLOOR v4 and CREATE_EXTRUSION_ROOF v2 back to DRAFT - owner's "Re-run, then sign" (row 5b-1967)
- [#1454](https://github.com/Ajmalpshaik/Heron-AI/pull/1454) 2026-11-26 - [H4] Two measuring cards take two elements: selected, or two ids typed (row 5b-2006, #1308)
- [#1455](https://github.com/Ajmalpshaik/Heron-AI/pull/1455) 2026-11-26 - Row 5b-2014 closed: the re-ranked backend is gone, and lexical and model answer with a read (#1333)
- [#1456](https://github.com/Ajmalpshaik/Heron-AI/pull/1456) 2026-11-26 - [H5] One clearance tool, every pipe through a sleeve, openings round insulation (#1088 MEP half)
- [#1458](https://github.com/Ajmalpshaik/Heron-AI/pull/1458) 2026-11-26 - [H6] D-207 name rules: family name patterns are * wildcards; grids and levels skip a taken name (row 5b-1879, #1088)
- [#1459](https://github.com/Ajmalpshaik/Heron-AI/pull/1459) 2026-11-26 - [S7c] Search index tuned by measurement (stemming, field weights)
- [#1464](https://github.com/Ajmalpshaik/Heron-AI/pull/1464) 2026-11-26 - [H1] Remove the usage counter on the owner's word (D-205, supersedes D-191)
- [#1465](https://github.com/Ajmalpshaik/Heron-AI/pull/1465) 2026-11-26 - [H6] One datum tool: CHECK_DATUMS_AGAINST_LINK merged into REPORT_LEVEL_ELEVATIONS v7, copy-monitored datums (row 5b-1878 (C), #1088) - stacked on #1458
- [#1467](https://github.com/Ajmalpshaik/Heron-AI/pull/1467) 2026-11-26 - Session note 2026-11-26: owner decisions by quiz, six helpers
- [#1468](https://github.com/Ajmalpshaik/Heron-AI/pull/1468) 2026-11-26 - No office's name built into Heron: neutral examples, no default prefix (row 5b-2062)
- [#1470](https://github.com/Ajmalpshaik/Heron-AI/pull/1470) 2026-11-26 - DELETE_ELEMENTS v5: the count stop is refused, not thrown (row 5b-2060)
- [#1471](https://github.com/Ajmalpshaik/Heron-AI/pull/1471) 2026-11-26 - [S7d] Card identity, purpose and domain audited for finding
- [#1472](https://github.com/Ajmalpshaik/Heron-AI/pull/1472) 2026-11-26 - [H7] CREATE_SHEETS v6: the copy job takes a bad copy back (row 5b-1935, #1156)
- [#1475](https://github.com/Ajmalpshaik/Heron-AI/pull/1475) 2026-11-26 - Record: check-gaps exit-3 label after D-203; confidence floor question after model2vec removal
- [#1481](https://github.com/Ajmalpshaik/Heron-AI/pull/1481) 2026-11-27 - Night 2026-11-26 Revit 2020: 46 cards signed and PROVEN, job files, eleven defect rows (5b-2065 to 5b-2075)
- [#1485](https://github.com/Ajmalpshaik/Heron-AI/pull/1485) 2026-11-27 - Four reports can now read empty, so their negative leg can be shown (#1477, #1478, #1480)
- [#1486](https://github.com/Ajmalpshaik/Heron-AI/pull/1486) 2026-11-27 - SAVE_DOCUMENT: saveAsPath and documentPath may be left out (row 5b-2065)
- [#1487](https://github.com/Ajmalpshaik/Heron-AI/pull/1487) 2026-11-27 - MOVE_ELEMENTS v5: refuse a zero offset instead of counting it as moved (row 5b-2069)
- [#1489](https://github.com/Ajmalpshaik/Heron-AI/pull/1489) 2026-11-28 - P1: privacy page for office IT, three example requests, by-hand install points at the lock
- [#1490](https://github.com/Ajmalpshaik/Heron-AI/pull/1490) 2026-11-28 - P2: standards copyright check - figures cited, no standard's text reproduced
- [#1491](https://github.com/Ajmalpshaik/Heron-AI/pull/1491) 2026-11-28 - P3 design: Heron's chat side as a versioned Claude Code plugin (for the owner's yes)
- [#1495](https://github.com/Ajmalpshaik/Heron-AI/pull/1495) 2026-11-28 - [S4] Family method: SAVE_DOCUMENT is PROVEN
- [#1496](https://github.com/Ajmalpshaik/Heron-AI/pull/1496) 2026-11-28 - Record the 2026-11-28 tool-finding test: 11 routing misses, 3 small defects, and its sentence set
- [#1500](https://github.com/Ajmalpshaik/Heron-AI/pull/1500) 2026-11-28 - Every chat's rules fit what the host delivers: host.chat under Claude Code's 4,096-character cap (row 5b-2080)
- [#1501](https://github.com/Ajmalpshaik/Heron-AI/pull/1501) 2026-11-28 - [S2] Host cleans the modeller's words before lookup
- [#1502](https://github.com/Ajmalpshaik/Heron-AI/pull/1502) 2026-11-28 - [S3] Card wording for the 2026-11-28 modeller misses
- [#1503](https://github.com/Ajmalpshaik/Heron-AI/pull/1503) 2026-11-28 - [S5] Family method on the owner's standard, a tool on every step
- [#1507](https://github.com/Ajmalpshaik/Heron-AI/pull/1507) 2026-11-28 - P4: Heron's chat side built as a Claude Code plugin folder (nothing published)
- [#1508](https://github.com/Ajmalpshaik/Heron-AI/pull/1508) 2026-11-28 - [S6] heron_method serves a long method one stage at a time
- [#1509](https://github.com/Ajmalpshaik/Heron-AI/pull/1509) 2026-11-28 - heron-ready checks Claude Code is 2.1.296 or later, which gives a chat all of Heron's rules (row 5b-2081)
- [#1517](https://github.com/Ajmalpshaik/Heron-AI/pull/1517) 2026-11-28 - [S7] Record the 2026-11-28 leftover findings and close the fixed rows
- [#1518](https://github.com/Ajmalpshaik/Heron-AI/pull/1518) 2026-11-28 - Q-100: the plugin template's .mcp.json changes with the client id
- [#1519](https://github.com/Ajmalpshaik/Heron-AI/pull/1519) 2026-11-28 - P5: Article 9 in plain words, and every chat gets the modeller's scope (D-211, Proposed)
- [#1520](https://github.com/Ajmalpshaik/Heron-AI/pull/1520) 2026-11-28 - P7: Heron's job methods as plugin skills (generated, one source)
- [#1522](https://github.com/Ajmalpshaik/Heron-AI/pull/1522) 2026-11-28 - P6: slash commands for common jobs (MCP prompts)
- [#1524](https://github.com/Ajmalpshaik/Heron-AI/pull/1524) 2026-11-28 - Articles 9 and 12c in Revit words, D-211 accepted: Ask to Keep is in Heron's Settings, and 12c loses its code word
- [#1525](https://github.com/Ajmalpshaik/Heron-AI/pull/1525) 2026-11-28 - Plugin follow-up: D-210 accepted, installed-Heron answers corrected (rows 5b-2084, 5b-2091)
- [#1527](https://github.com/Ajmalpshaik/Heron-AI/pull/1527) 2026-11-28 - P8: Heron's plugin published from a plugin-release branch (nothing released yet)
- [#1528](https://github.com/Ajmalpshaik/Heron-AI/pull/1528) 2026-11-28 - [A1] Cross-drive relpath in batch-prove, and three stale card texts
- [#1529](https://github.com/Ajmalpshaik/Heron-AI/pull/1529) 2026-11-28 - [A3] Docs and hand-backs say a long method comes summary-first
- [#1530](https://github.com/Ajmalpshaik/Heron-AI/pull/1530) 2026-11-28 - A session brings the main Heron folder up to date itself, after its checks (D-213, Proposed)
- [#1532](https://github.com/Ajmalpshaik/Heron-AI/pull/1532) 2026-11-28 - P7 follow-up: a staged job's skill asks for its summary, then each stage
- [#1533](https://github.com/Ajmalpshaik/Heron-AI/pull/1533) 2026-11-28 - [A2] A method is offered only for requests it fits; family method needs complete
- [#1534](https://github.com/Ajmalpshaik/Heron-AI/pull/1534) 2026-11-28 - P6 follow-up: the prompts seen in a headless Claude Code, and the plan note
- [#1535](https://github.com/Ajmalpshaik/Heron-AI/pull/1535) 2026-11-28 - [S8a] Family methods on the owner's standard (hosted, door/window, lighting, line-based, MEP fitting, structural, replace)
- [#1536](https://github.com/Ajmalpshaik/Heron-AI/pull/1536) 2026-11-28 - [S8b] Family methods on the owner's standard (adaptive, detail, mass, pattern-based, profile, tag)
- [#1537](https://github.com/Ajmalpshaik/Heron-AI/pull/1537) 2026-11-28 - [S9] MEP job methods on the owner's standard
- [#1538](https://github.com/Ajmalpshaik/Heron-AI/pull/1538) 2026-11-28 - [S11] Building and model-setup job methods on the owner's standard
- [#1539](https://github.com/Ajmalpshaik/Heron-AI/pull/1539) 2026-11-28 - [S10] Drawing and view job methods on the owner's standard
- [#1540](https://github.com/Ajmalpshaik/Heron-AI/pull/1540) 2026-11-28 - [S12] Model health and data job methods on the owner's standard
- [#1541](https://github.com/Ajmalpshaik/Heron-AI/pull/1541) 2026-11-28 - [F1] Final sweep of 2026-11-28: hidden note rules, stale card headers, proofreading
- [#1552](https://github.com/Ajmalpshaik/Heron-AI/pull/1552) 2026-11-28 - [R1] Record the last findings of 2026-11-28
- [#1565](https://github.com/Ajmalpshaik/Heron-AI/pull/1565) 2026-12-01 - Record audit findings 5b-2100 to 5b-2108 (#1556 to #1564)
- [#1569](https://github.com/Ajmalpshaik/Heron-AI/pull/1569) 2026-12-01 - [5b-2109] Connector roles: primary and links may be left out, and the sweep for that shape
- [#1554](https://github.com/Ajmalpshaik/Heron-AI/pull/1554) 2026-12-01 - Family creation: the owner's plane and connector rules; connectors on a form's own face

</details>

---

## v0.3.0 - 2026-11-22

**The release that tells a modeller what Heron can do and how to install it, after a week of field
reports fixed.** 119 pull requests were merged between the v0.2.0 tag and this release's own pull
request - every one is listed at the end of this section.

### New for a modeller

- **The [Revit tool catalogue](docs/guide/revit-tool-catalogue.md)** - every live tool, by job: what it
  does, how you reach it, what to select and say, what you get, and the Revit releases it is built for
  and proved on. Written by `tools/generate-tool-catalogue.py` from the tool cards and the ribbon code,
  so nothing on it is typed by a person, and a test fails when it falls behind the cards.
- **[Installing Heron](docs/guide/install.md)** - the install from download to first request, which
  Revit releases were actually run, turning on changes, troubleshooting, updating and removing.
- **The README is a landing page** with short guide pages ([#1092](https://github.com/Ajmalpshaik/Heron-AI/pull/1092)),
  and an Install section for modellers now the "please do not install" notice is gone
  ([D-190](docs/decisions/D-190.md), [#1132](https://github.com/Ajmalpshaik/Heron-AI/pull/1132)).
- **New tools, all DRAFT until proved:** extend a roof to meet another roof
  ([#1147](https://github.com/Ajmalpshaik/Heron-AI/pull/1147), [#1168](https://github.com/Ajmalpshaik/Heron-AI/pull/1168)),
  report roof slopes ([#1192](https://github.com/Ajmalpshaik/Heron-AI/pull/1192)), move a view filter up
  or down its list ([#1027](https://github.com/Ajmalpshaik/Heron-AI/pull/1027)), and check levels and
  grids against a linked model. **Shape wall tops to the roof** is new and proved
  ([#890](https://github.com/Ajmalpshaik/Heron-AI/pull/890)).
- **"Make sheets" and "make sheets from a spreadsheet" are one tool**, CREATE_SHEETS v4
  ([D-193](docs/DECISIONS.md), [#1157](https://github.com/Ajmalpshaik/Heron-AI/pull/1157)).
- **Location data** - a room's or space's name and number into two parameters, with linked rooms when
  asked: ASSIGN_LOCATION_DATA v3, DRAFT ([#1050](https://github.com/Ajmalpshaik/Heron-AI/pull/1050)).

### Fixed from field reports

- **Tools repaired after the owner's reports** from real jobs: tags, moves and schedules
  ([#887](https://github.com/Ajmalpshaik/Heron-AI/pull/887)); parameters, placement and types
  ([#889](https://github.com/Ajmalpshaik/Heron-AI/pull/889)); roofs, wall tops and deleting
  ([#890](https://github.com/Ajmalpshaik/Heron-AI/pull/890)); MEP, view, filter and picture tools
  ([#1107](https://github.com/Ajmalpshaik/Heron-AI/pull/1107)); 21 model tools
  ([#1101](https://github.com/Ajmalpshaik/Heron-AI/pull/1101)); family-editor tools and connector faces
  ([#1108](https://github.com/Ajmalpshaik/Heron-AI/pull/1108), [#1236](https://github.com/Ajmalpshaik/Heron-AI/pull/1236));
  view filters read from the view template ([#1133](https://github.com/Ajmalpshaik/Heron-AI/pull/1133));
  flex duct and camera framing ([#1134](https://github.com/Ajmalpshaik/Heron-AI/pull/1134)); a ceiling
  sprinkler's level ([#1173](https://github.com/Ajmalpshaik/Heron-AI/pull/1173)).
- **A fixed tool goes back to DRAFT until it is proved again**, because a proof is about the code it was
  taken on (D-30). So this release has **fewer** usable tools than v0.2.0, not more: 65 cards went from
  PROVEN back to DRAFT with their fixes, and 23 were proved and signed on Revit 2024
  ([#1016](https://github.com/Ajmalpshaik/Heron-AI/pull/1016), [#1178](https://github.com/Ajmalpshaik/Heron-AI/pull/1178), [#1186](https://github.com/Ajmalpshaik/Heron-AI/pull/1186)).
  At this tag: **482 PROVEN, 129 DRAFT, 135 retired** (v0.2.0: 524, 83, 134).
- **Asking in your own words reaches the right tool more often** - plain questions no longer land on a
  tool that writes, and many requests that missed now reach their tool
  ([#1140](https://github.com/Ajmalpshaik/Heron-AI/pull/1140), [#1183](https://github.com/Ajmalpshaik/Heron-AI/pull/1183),
  [#1190](https://github.com/Ajmalpshaik/Heron-AI/pull/1190), [#1199](https://github.com/Ajmalpshaik/Heron-AI/pull/1199),
  [#1258](https://github.com/Ajmalpshaik/Heron-AI/pull/1258) and others below).

### Safer and clearer in Revit

- **Every answer ends with one outcome word**, so a chat cannot report a refusal as a success
  ([#1064](https://github.com/Ajmalpshaik/Heron-AI/pull/1064), [#1109](https://github.com/Ajmalpshaik/Heron-AI/pull/1109), [#1181](https://github.com/Ajmalpshaik/Heron-AI/pull/1181)).
- **A refusal says whether the rollback held**; a read that would commit a change is refused; a stopped
  Admin or Publish job says its outside work stands ([#1105](https://github.com/Ajmalpshaik/Heron-AI/pull/1105), [#1182](https://github.com/Ajmalpshaik/Heron-AI/pull/1182), [#1211](https://github.com/Ajmalpshaik/Heron-AI/pull/1211)).
- **The bridge keeps listening, and two open models with the same title are told apart**
  ([#1146](https://github.com/Ajmalpshaik/Heron-AI/pull/1146)).
- **A tool is skipped on a Revit release it does not claim** ([#1195](https://github.com/Ajmalpshaik/Heron-AI/pull/1195)),
  and **a tool held at DRAFT on purpose is refused as held, with its reason** ([#1255](https://github.com/Ajmalpshaik/Heron-AI/pull/1255)).
- **A write's read-back says "asked, did not change"** for elements Revit left as they were
  ([#1238](https://github.com/Ajmalpshaik/Heron-AI/pull/1238)).

### Under the hood

- **Search compares vectors in plain Python; `sqlite-vec` is removed** ([D-194](docs/DECISIONS.md), [#1189](https://github.com/Ajmalpshaik/Heron-AI/pull/1189)).
- **`opentelemetry-api` 1.44.0 -> 1.45.2** in the lock, for two security advisories ([#897](https://github.com/Ajmalpshaik/Heron-AI/pull/897)).
- **Every new finding becomes a GitHub issue at once** ([D-187](docs/DECISIONS.md), [#1097](https://github.com/Ajmalpshaik/Heron-AI/pull/1097)),
  and the defect and check registers were moved to issues and archived ([#961](https://github.com/Ajmalpshaik/Heron-AI/pull/961), [#1017](https://github.com/Ajmalpshaik/Heron-AI/pull/1017), [#1020](https://github.com/Ajmalpshaik/Heron-AI/pull/1020), [#1232](https://github.com/Ajmalpshaik/Heron-AI/pull/1232)).
- **CI builds the bridge test host and runs the MCP suites on the pinned lock** ([#1229](https://github.com/Ajmalpshaik/Heron-AI/pull/1229)).
- **The version is 0.3.0** in `Directory.Build.props`, the bridge client and `platform/heron-products.json`.

### Still owed

- **Not signed.** No code-signing certificate yet; the Setup's name says `unsigned` ([D-173](docs/decisions/D-173.md), [D-190](docs/decisions/D-190.md)).
- **The v0.3.0 Setup itself** - the release notes say what was run with it and what was not.
- **Revit 2021, 2022, 2023 and 2025 have never been run.** On 2026 and 2027 Heron is built and was
  installed by v0.2.0's Setup, with next to no tool proved on them; Revit loading a Setup's own build is
  still to be checked.

<details>
<summary>Every pull request merged between v0.2.0 and this release (119)</summary>

- [#871](https://github.com/Ajmalpshaik/Heron-AI/pull/871) 2026-11-17 - Register cleanup, fragment-issue fixes, the owner's decisions recorded, and every decided item built
- [#886](https://github.com/Ajmalpshaik/Heron-AI/pull/886) 2026-11-16 - Repair rows 5b-1750, 5b-1710, 5b-1711: family in front read back, a region of a plan, a store warning that names what to do
- [#887](https://github.com/Ajmalpshaik/Heron-AI/pull/887) 2026-11-16 - Field reports #853/#854: tags, move and schedules repaired - six cards back to DRAFT, Group OC to prove them
- [#889](https://github.com/Ajmalpshaik/Heron-AI/pull/889) 2026-11-16 - Field report #853: parameters, placement and types - rows 5b-1703 to 5b-1708, five cards back to DRAFT, Group OB
- [#890](https://github.com/Ajmalpshaik/Heron-AI/pull/890) 2026-11-16 - Field reports #852-#854: slope chosen roof edges, wall tops shaped to the roof, column top level, walls a delete detaches - Group OE (DO NOT MERGE until proven)
- [#895](https://github.com/Ajmalpshaik/Heron-AI/pull/895) 2026-11-16 - Rows 5b-1739, 5b-1740 and 5b-1821: circuit-naming asks when two parameters share a word, need notes below a name are served, run records say the door's word
- [#897](https://github.com/Ajmalpshaik/Heron-AI/pull/897) 2026-11-16 - opentelemetry-api 1.44.0 -> 1.45.2 in requirements-lock.txt, for Dependabot alerts 1 and 2 (GHSA-xcq7-p3pf-p88h, GHSA-mf5v-w3w3-f6cg)
- [#961](https://github.com/Ajmalpshaik/Heron-AI/pull/961) 2026-11-16 - Open defect rows moved to 63 GitHub issues (#898-#960), finished rows closed
- [#1010](https://github.com/Ajmalpshaik/Heron-AI/pull/1010) 2026-11-18 - Research note 51 and its build order: QA reports, office checklists, Group Policy, provenance; D-177 to D-180
- [#1016](https://github.com/Ajmalpshaik/Heron-AI/pull/1016) 2026-11-17 - Night 2026-11-16/17 on Revit 2024: Group OI - 21 DRAFT cards proved and signed by Ajmal PS, rows 5b-1841..1843
- [#1017](https://github.com/Ajmalpshaik/Heron-AI/pull/1017) 2026-11-16 - Questions, NEEDS-CHECKING groups and work-note items tracked as GitHub issues (#962-#1015)
- [#1018](https://github.com/Ajmalpshaik/Heron-AI/pull/1018) 2026-11-16 - Archive tools: NEEDS-CHECKING layout no longer crashes (5b-1583, 5b-1752); moved rows can be archived
- [#1019](https://github.com/Ajmalpshaik/Heron-AI/pull/1019) 2026-11-17 - Sitting 2026-11-16/17: Groups OF, OB, EO, NV on Revit 2024 - 6 PASS, 2 NEEDS REVIEW, the rest NOT RUN with why, row 5b-1844 (records only)
- [#1020](https://github.com/Ajmalpshaik/Heron-AI/pull/1020) 2026-11-17 - Archive: 509 finished or GitHub-tracked defect rows and 169 struck checks moved out of the two big registers
- [#1021](https://github.com/Ajmalpshaik/Heron-AI/pull/1021) 2026-11-19 - refit-room-elevations v2: find the elevation marker's room through a floor plan (row 5b-1859, repairs 5b-1843)
- [#1022](https://github.com/Ajmalpshaik/Heron-AI/pull/1022) 2026-11-19 - Row 5b-1847: plain "add a wall" sentences reach CREATE_WALL - repairs row 5b-1844
- [#1023](https://github.com/Ajmalpshaik/Heron-AI/pull/1023) 2026-11-19 - Reference planes on a coloured subcategory: widen CREATE_LINE_STYLE and SET_FAMILY_PLANE_REFERENCE (both DRAFT)
- [#1024](https://github.com/Ajmalpshaik/Heron-AI/pull/1024) 2026-11-19 - Row 5b-1850: FRAME_ELEMENTS_IN_CAMERA measures the eye from the lowest level, not the busiest
- [#1025](https://github.com/Ajmalpshaik/Heron-AI/pull/1025) 2026-11-19 - Row 5b-1851: an unasked save when ACTIVATE_DOCUMENT switches - v3 reads it back
- [#1026](https://github.com/Ajmalpshaik/Heron-AI/pull/1026) 2026-11-19 - D-166 is built, not yet run in Revit: its Owed section and the D-19, D-106, D-150 lines say so
- [#1027](https://github.com/Ajmalpshaik/Heron-AI/pull/1027) 2026-11-19 - REORDER_VIEW_FILTERS at DRAFT: move one filter up or down a view's filter list
- [#1037](https://github.com/Ajmalpshaik/Heron-AI/pull/1037) 2026-11-19 - Group OK: tracked as GitHub issue #1034
- [#1045](https://github.com/Ajmalpshaik/Heron-AI/pull/1045) 2026-11-19 - Issues #1036, #1038, #1039 for what #1010 left owed: Group OJ, Q-93, row 5b-1848
- [#1046](https://github.com/Ajmalpshaik/Heron-AI/pull/1046) 2026-11-19 - Row 5b-1850 moves to issue #908: the camera fix's Revit run is owed there
- [#1048](https://github.com/Ajmalpshaik/Heron-AI/pull/1048) 2026-11-19 - Row 5b-1700 moved to issue #910: its one open question is the owner's
- [#1049](https://github.com/Ajmalpshaik/Heron-AI/pull/1049) 2026-11-19 - Row 5b-1851 and Group OL: tracked as GitHub issue #1035
- [#1050](https://github.com/Ajmalpshaik/Heron-AI/pull/1050) 2026-11-20 - ASSIGN_LOCATION_DATA v3: room or space name and number into two parameters, storey checked, linked rooms when asked - DRAFT
- [#1061](https://github.com/Ajmalpshaik/Heron-AI/pull/1061) 2026-11-20 - Tick what #871 finished, and bring ISSUES.md up to date
- [#1064](https://github.com/Ajmalpshaik/Heron-AI/pull/1064) 2026-11-20 - Chat-side outcome words, server fixes and job methods (#1043, #952, #953, #960)
- [#1065](https://github.com/Ajmalpshaik/Heron-AI/pull/1065) 2026-11-20 - Stage 2: #1032 resolve names a retired tool's replacement; #937, #1015, #1007 registers and work notes tidied
- [#1068](https://github.com/Ajmalpshaik/Heron-AI/pull/1068) 2026-11-20 - Fix 15 rows of issues #936, #938, #939, #940: register tools, gates, test sweep, brain
- [#1073](https://github.com/Ajmalpshaik/Heron-AI/pull/1073) 2026-11-20 - Revit runs 2026-11-20: #814, #1030 closed; #1042, #1044, #899, #904, #909, #1036 runs (rows 5b-1870, 1871, 1876, 1881, 1882)
- [#1074](https://github.com/Ajmalpshaik/Heron-AI/pull/1074) 2026-11-20 - Owner's answers in code: empty absent binds, dictionary entries whole, one-reason refusals as strings, honest rollback verdict (#1041, #912, #911)
- [#1075](https://github.com/Ajmalpshaik/Heron-AI/pull/1075) 2026-11-20 - Owner's answers for #1038, #916, #911 and #925; return card v10 skips a blank cell first
- [#1076](https://github.com/Ajmalpshaik/Heron-AI/pull/1076) 2026-11-20 - Seven Revit tools changed on the owner's answers: #924, #921, #926 (5b-1427, 5b-414)
- [#1084](https://github.com/Ajmalpshaik/Heron-AI/pull/1084) 2026-11-20 - Rows 5b-472, 5b-1548, 5b-1671: one QA label, stale DRAFT words, roof joins (#926, #918)
- [#1085](https://github.com/Ajmalpshaik/Heron-AI/pull/1085) 2026-11-20 - After #1068: owner's answer on 5b-1162, new rows moved to issues #1081-#1083, PC runs NI7 and NI8 tracked
- [#1086](https://github.com/Ajmalpshaik/Heron-AI/pull/1086) 2026-11-20 - Revit runs 2026-11-20, part 2: HP1-HP5, BB4, DW3, DW4, JG3 held; row 5b-1221 finding
- [#1091](https://github.com/Ajmalpshaik/Heron-AI/pull/1091) 2026-11-20 - Revit runs 2026-11-20, part 3: BC5, EE7, NG6, CL9, CL10 held; EE8 (b), CL11 2020 half
- [#1092](https://github.com/Ajmalpshaik/Heron-AI/pull/1092) 2026-11-20 - Docs: README becomes a landing page, with short linked guide pages and brand diagrams
- [#1093](https://github.com/Ajmalpshaik/Heron-AI/pull/1093) 2026-11-20 - Revit runs 2026-11-20, part 4: NP5, BZ7 held; CI6 Material half
- [#1094](https://github.com/Ajmalpshaik/Heron-AI/pull/1094) 2026-11-20 - Register tidy-up: #1066 recorded, next-steps note retired, spec parts 00-00d read whole, sheets duplicate check (#937 #1007 #1015 #1066 #1072 #1080)
- [#1096](https://github.com/Ajmalpshaik/Heron-AI/pull/1096) 2026-11-20 - Knowledge library rules (#1006): version check, add-on sizes, packet confidence, licence and BIM-standard records, plain words
- [#1097](https://github.com/Ajmalpshaik/Heron-AI/pull/1097) 2026-11-20 - Every new finding is a GitHub issue at once (D-187): open-issue tool and heron-issue-recorder agent
- [#1098](https://github.com/Ajmalpshaik/Heron-AI/pull/1098) 2026-11-20 - Windows-PC test fixes: three suites (#1055) and the routing suites on the trained model (#958)
- [#1101](https://github.com/Ajmalpshaik/Heron-AI/pull/1101) 2026-11-20 - Fix 21 model tools for #946-#950, #1005, 5b-1881 and 5b-1221 - all DRAFT, Group OU
- [#1105](https://github.com/Ajmalpshaik/Heron-AI/pull/1105) 2026-11-20 - Add-in fixes for #932, #933, #934, #1057: refusals say whether the rollback held, waits name their run, undo reaches the run record, bridge caps an answer
- [#1106](https://github.com/Ajmalpshaik/Heron-AI/pull/1106) 2026-11-20 - Fix seven register, proof, gate and resolver issues (#1056, #1062, #1067, #1071, #1081, #1083)
- [#1107](https://github.com/Ajmalpshaik/Heron-AI/pull/1107) 2026-11-20 - MEP, view, filter and picture tools: fixes for #942, #943, #951, #1053, #1058, #935, #1060 (DRAFT until Group OR runs)
- [#1108](https://github.com/Ajmalpshaik/Heron-AI/pull/1108) 2026-11-20 - Family-editor fixes: 13 tools back to DRAFT with Group OT, tall geometry in columns, connector face pick (#944, #945, #1029, #1028, #1051, #1044)
- [#1109](https://github.com/Ajmalpshaik/Heron-AI/pull/1109) 2026-11-20 - Chat-side outcome words, the model hold after a restart, health and the pin, two add-in fixes (#952 #953 #960 #1031 #1033 #1043 #1082)
- [#1120](https://github.com/Ajmalpshaik/Heron-AI/pull/1120) 2026-11-20 - Revit 2024 runs: OI28, OM2-OM6, DX4, EA2, DH9/ER10 2024 halves; 5b-1842 cause
- [#1124](https://github.com/Ajmalpshaik/Heron-AI/pull/1124) 2026-11-20 - Routing: the last two renames on the owner's backend (#958, row 5b-1882)
- [#1129](https://github.com/Ajmalpshaik/Heron-AI/pull/1129) 2026-11-20 - Track rows 5b-1884 and 5b-1923 in #1125; record the owner's answer on 5b-1862
- [#1131](https://github.com/Ajmalpshaik/Heron-AI/pull/1131) 2026-11-20 - D-187 write-backs for #1101's findings: issues #1126, #1128, #1130
- [#1132](https://github.com/Ajmalpshaik/Heron-AI/pull/1132) 2026-11-20 - README: modellers can install now - an Install section for the unsigned v0.2.0 (D-190)
- [#1133](https://github.com/Ajmalpshaik/Heron-AI/pull/1133) 2026-11-20 - View filter template checks read from the template: APPLY_VIEW_FILTER v3 and COPY_VIEW_FILTERS v3 (rows 5b-1916, 5b-1917)
- [#1134](https://github.com/Ajmalpshaik/Heron-AI/pull/1134) 2026-11-20 - convert-to-flex-duct v2 (#1119), frame-elements-in-camera v8 (5b-1870), Group JB always vertical (5b-1883)
- [#1135](https://github.com/Ajmalpshaik/Heron-AI/pull/1135) 2026-11-21 - Usage counter (#1006 WN-12, D-191): which clauses helped, on the modeller's word, nudging less than one rank
- [#1137](https://github.com/Ajmalpshaik/Heron-AI/pull/1137) 2026-11-20 - Docs tidy-up: PROJECT-MAP names heron-issue-recorder, Status links point at What is proven, stale words of rows 5b-1892/1894/1895/1897 (#1113 #1117 #1099)
- [#1139](https://github.com/Ajmalpshaik/Heron-AI/pull/1139) 2026-11-20 - Tool fixes: bare-catch share, code read as links, one tree per score-routing run (#1122, #1095, #1089)
- [#1140](https://github.com/Ajmalpshaik/Heron-AI/pull/1140) 2026-11-20 - Routing: plain questions off writes, requests to their tools, two lookup checks (#954-#959, #1039, #1054, #1078)
- [#1141](https://github.com/Ajmalpshaik/Heron-AI/pull/1141) 2026-11-20 - Row 5b-1882 part 1: the owner's insulation question reaches READ_ELEMENT_PARAMETERS
- [#1146](https://github.com/Ajmalpshaik/Heron-AI/pull/1146) 2026-11-20 - Issue #1102: the bridge keeps listening, same-title models told apart, the chat reads the add-in's new fields
- [#1147](https://github.com/Ajmalpshaik/Heron-AI/pull/1147) 2026-11-20 - EXTEND_ROOF_TO_ROOF (DRAFT): a roof by extrusion extended to meet another roof, measured by rays (#1087)
- [#1148](https://github.com/Ajmalpshaik/Heron-AI/pull/1148) 2026-11-20 - Diagrams in the other docs move to the brand palette - colours only (#1116, D-149)
- [#1150](https://github.com/Ajmalpshaik/Heron-AI/pull/1150) 2026-11-21 - D-192 (Proposed): a new family and an export of families open no transaction group in the model (#1121, #941)
- [#1152](https://github.com/Ajmalpshaik/Heron-AI/pull/1152) 2026-11-21 - Row 5b-1882 tracked as issue #1127 (D-187 housekeeping after #1140)
- [#1154](https://github.com/Ajmalpshaik/Heron-AI/pull/1154) 2026-11-21 - Checking-tool fixes: row_links, batch-prove legs and retired cards, next-id reads issues (#1138, #1149, #1153, #1145)
- [#1155](https://github.com/Ajmalpshaik/Heron-AI/pull/1155) 2026-11-21 - The owner's delegated choices: NO6 is a Revit run, the ribbon note becomes docs/52, two agents are T1 (#1015 #1007 #937)
- [#1157](https://github.com/Ajmalpshaik/Heron-AI/pull/1157) 2026-11-21 - "Make sheets" and "Make sheets from a spreadsheet" become one tool: CREATE_SHEETS v4 (DRAFT), D-193 (#1080)
- [#1168](https://github.com/Ajmalpshaik/Heron-AI/pull/1168) 2026-11-21 - Roof by footprint extended from 2022 (EXTEND_ROOF_TO_ROOF v2, DRAFT); door and roof questions reach their reads (#1143, #1130, #1078)
- [#1171](https://github.com/Ajmalpshaik/Heron-AI/pull/1171) 2026-11-21 - batch-prove gives the refusal as DID NOT RUN's reason; ACTIVATE_DOCUMENT is offered for opening a file by path (rows 5b-1942, 5b-1943)
- [#1173](https://github.com/Ajmalpshaik/Heron-AI/pull/1173) 2026-11-21 - REPORT_SPRINKLER_NETWORK v2: a ceiling sprinkler's level from Schedule Level (#1126); Group PD for row 106
- [#1178](https://github.com/Ajmalpshaik/Heron-AI/pull/1178) 2026-11-21 - Revit 2024 runs 2026-11-21: OI31 and Group OY pass, OU21/OU22 on 2024, four faults recorded
- [#1179](https://github.com/Ajmalpshaik/Heron-AI/pull/1179) 2026-11-21 - Record row 5b-1952: questions about a Revit file by its path miss READ_MODEL_FILE_INFO (#1177)
- [#1180](https://github.com/Ajmalpshaik/Heron-AI/pull/1180) 2026-11-21 - No-Revit fixes for #950, #1005, #1112, #1114: five cards DRAFT (Group PE), open-documents read answers whatever the pin
- [#1181](https://github.com/Ajmalpshaik/Heron-AI/pull/1181) 2026-11-21 - Every tool that labels its ending says an outcome word; the doors and heron_resolve choose a provider in one order (#952 #953 #1033 #1043)
- [#1182](https://github.com/Ajmalpshaik/Heron-AI/pull/1182) 2026-11-21 - Add-in: a stopped Admin/Publish job says its outside work stands; a read that commits is refused; memory and pipe-client log lines (#1151, #932)
- [#1183](https://github.com/Ajmalpshaik/Heron-AI/pull/1183) 2026-11-21 - Routing: a level's elevation, a roof by footprint, filter order, joins, spreadsheet return and datum copy reach their tools (#1158 #1159 #1054, part of #956 #1039)
- [#1184](https://github.com/Ajmalpshaik/Heron-AI/pull/1184) 2026-11-21 - Skills, job methods and two tool messages (#959, #960, #1125)
- [#1185](https://github.com/Ajmalpshaik/Heron-AI/pull/1185) 2026-11-21 - Family tools for #1111: divided-surface counts, a loop crossing itself, lists printed twice - all DRAFT, Group PB
- [#1186](https://github.com/Ajmalpshaik/Heron-AI/pull/1186) 2026-11-21 - Group OX on Revit 2024: OX1 and OX2 pass (D-192)
- [#1189](https://github.com/Ajmalpshaik/Heron-AI/pull/1189) 2026-11-21 - Search: name a card the model cuts before its job (5b-320); D-194 - vectors compared in plain Python, sqlite-vec removed (5b-1171, 5b-1955); 5b-107 closed
- [#1190](https://github.com/Ajmalpshaik/Heron-AI/pull/1190) 2026-11-21 - Routing words: questions that reached a write now reach the read (#1130 fixed; #954, #955, #1078, #1127 partly)
- [#1191](https://github.com/Ajmalpshaik/Heron-AI/pull/1191) 2026-11-21 - A level's elevation goes to the PROVEN write: row 5b-1938's sentences move to WRITE_ELEMENT_PARAMETERS (5b-1950 part, 5b-1947 tried)
- [#1192](https://github.com/Ajmalpshaik/Heron-AI/pull/1192) 2026-11-21 - REPORT_ROOF_SLOPES (DRAFT), a read for a roof's pitch; roof count and touching questions reach reads (#1161)
- [#1193](https://github.com/Ajmalpshaik/Heron-AI/pull/1193) 2026-11-21 - Object-style material questions reach LIST_CATEGORIES more often (#1188, half repaired)
- [#1195](https://github.com/Ajmalpshaik/Heron-AI/pull/1195) 2026-11-21 - The doors skip a card that does not claim the Revit in front (row 5b-1131, #953)
- [#1198](https://github.com/Ajmalpshaik/Heron-AI/pull/1198) 2026-11-21 - A skill runner (row 141), and the ten skill job files made current (row 5b-1956)
- [#1199](https://github.com/Ajmalpshaik/Heron-AI/pull/1199) 2026-11-21 - Routing, the rest of #956: keynote, text-note wording, viewports and walls not joining fixed; 1832, 1946, 1950 moved on
- [#1205](https://github.com/Ajmalpshaik/Heron-AI/pull/1205) 2026-11-21 - Grids say what they made in findings, an offset copy needs only the offset, a list printed twice is named (#1174, #1175, #1162)
- [#1206](https://github.com/Ajmalpshaik/Heron-AI/pull/1206) 2026-11-21 - Issues #944 and #945: the Revit checks rows 5b-1351 and 5b-1702 still owe, and OT29 and OT30 brought up to date
- [#1208](https://github.com/Ajmalpshaik/Heron-AI/pull/1208) 2026-11-21 - Open items of #935, #1057, #1006: an owed Revit reading (OR29), the owner's questions recorded (Q-95, Q-96), Q-94 answered, open-issue.py finds colour-marked questions
- [#1210](https://github.com/Ajmalpshaik/Heron-AI/pull/1210) 2026-11-21 - Job methods say each card's real status; builders work step 5 keeps the face (#960)
- [#1211](https://github.com/Ajmalpshaik/Heron-AI/pull/1211) 2026-11-21 - A lost read answer says it reached Revit; a carried id list mixing two models is refused; D-195 Proposed for Finalize (#932, #933, #934)
- [#1212](https://github.com/Ajmalpshaik/Heron-AI/pull/1212) 2026-11-21 - WN-7 (#1005): eight reading tools count what they pass over (D-64) - all DRAFT, Group PK
- [#1215](https://github.com/Ajmalpshaik/Heron-AI/pull/1215) 2026-11-21 - Warnings name their elements; a picture's longest side is the width asked (5b-1889, 5b-1890, #1112) - Group PM
- [#1223](https://github.com/Ajmalpshaik/Heron-AI/pull/1223) 2026-11-21 - Row 132: three skill sentences reach the read that answers them (#959)
- [#1224](https://github.com/Ajmalpshaik/Heron-AI/pull/1224) 2026-11-21 - Issue #1028: no save-helper model - the family in front is saved after the group; family checks owed
- [#1226](https://github.com/Ajmalpshaik/Heron-AI/pull/1226) 2026-11-21 - Show door offers only what it runs (#1176); file-info, roof pitch and object-style routing (#1177, #1187, #1188); #1039 and #1169 measured
- [#1228](https://github.com/Ajmalpshaik/Heron-AI/pull/1228) 2026-11-21 - House-rule skills checked against main: four corrected, one defect recorded (row 5b-1963, #1222)
- [#1229](https://github.com/Ajmalpshaik/Heron-AI/pull/1229) 2026-11-21 - CI tests job: build the bridge host, run the MCP SDK suites on the pinned lock - not-runnable list 10 -> 1
- [#1230](https://github.com/Ajmalpshaik/Heron-AI/pull/1230) 2026-11-21 - Job methods stop serving a closed GUID gap and three stale status lines (#960, row 5b-1981)
- [#1232](https://github.com/Ajmalpshaik/Heron-AI/pull/1232) 2026-11-21 - Register audit: every owed group tracked by an open issue, done checks taken off (D-187)
- [#1235](https://github.com/Ajmalpshaik/Heron-AI/pull/1235) 2026-11-21 - Work notes: three finished notes retired, every open item linked to its issue
- [#1236](https://github.com/Ajmalpshaik/Heron-AI/pull/1236) 2026-11-21 - ADD_FAMILY_CONNECTOR v7 - only a face facing out, at the point given, counts (#1029); #1051 closed out, item D fixed (#1227) - DRAFT, Group PO
- [#1237](https://github.com/Ajmalpshaik/Heron-AI/pull/1237) 2026-11-21 - Gate knows a declared dropped count; category overrides says NOT READ on a failed read
- [#1238](https://github.com/Ajmalpshaik/Heron-AI/pull/1238) 2026-11-22 - Row 5b-1903, D-196: a write's read-back says "asked, did not change" for handed elements Revit did not change (closes #1057)
- [#1239](https://github.com/Ajmalpshaik/Heron-AI/pull/1239) 2026-11-21 - Status pages after the merges of 2026-11-21: handover, balance of work, README's proven line
- [#1240](https://github.com/Ajmalpshaik/Heron-AI/pull/1240) 2026-11-22 - Thirteen open 5b rows moved to issues; five fixed (5b-1833, 1834, 1837, 1838, 1883) with Group PP
- [#1241](https://github.com/Ajmalpshaik/Heron-AI/pull/1241) 2026-11-21 - Review of the 2026-11-21 merges: stale text corrected, retired cards refused by two report tools, one owner decision recorded (5b-1967)
- [#1255](https://github.com/Ajmalpshaik/Heron-AI/pull/1255) 2026-11-21 - A tool held at DRAFT on purpose is refused as held, with its reason (row 5b-1960, #1209)
- [#1256](https://github.com/Ajmalpshaik/Heron-AI/pull/1256) 2026-11-21 - Row 132: record the owner's-PC re-ranker result (#1223)
- [#1257](https://github.com/Ajmalpshaik/Heron-AI/pull/1257) 2026-11-21 - Job files for every DRAFT card whose NEEDS-CHECKING group had none, per release and model, with an index (OY6-OY8 included) - not run
- [#1258](https://github.com/Ajmalpshaik/Heron-AI/pull/1258) 2026-11-21 - Routing words: duct tags, load units, area schemes and doors in a wall reach their tool; 5b-1832 fixed (#955, #956, #958, #1127)
- [#1261](https://github.com/Ajmalpshaik/Heron-AI/pull/1261) 2026-11-21 - PC run: re-ranked routing for rows 5b-1548, 5b-1671, 5b-472 (#1090)
- [#1263](https://github.com/Ajmalpshaik/Heron-AI/pull/1263) 2026-11-22 - Row 5b-1986 (#1262): a decision marked Accepted on words the owner did not say
- [#1264](https://github.com/Ajmalpshaik/Heron-AI/pull/1264) 2026-11-22 - Housekeeping 2026-11-22: branches cleared, one stale pointer fixed

</details>

---

## v0.2.0 - 2026-11-16

**One file to install.** `HeronSetup-0.2.0-unsigned.exe` puts Heron into every Revit on the PC, 2020 to
2027, for your own Windows user, with no administrator rights, and adds Heron to **Settings › Apps ›
Installed apps** with Uninstall ([D-167](docs/decisions/D-167.md)). Its window is Heron's own branded
installer, with two ticks: *Set up Heron's AI side too* and *Add Heron to Claude Code*.

- Run on the owner's PC on 2026-11-16: installed into Revit 2020, 2024, 2026 and 2027, its Python side
  said READY, and Uninstall took everything back out. Revit 2021, 2022, 2023 and 2025 not run.
- Not signed. At this tag: 524 PROVEN, 83 DRAFT, 134 retired.
- [Release page](https://github.com/Ajmalpshaik/Heron-AI/releases/tag/v0.2.0).

## v0.1.0 - 2026-10-08

**The first release**, published on the owner's word so a new teammate could install Heron.
`heron-project.zip` holds the Heron folder with `HeronInstaller.exe` at its top; the installer
downloads the add-in for each Revit ticked and checks every file against `checksums.txt`. Python and
its packages were set up by hand. Not signed. At this tag: 321 PROVEN, 158 DRAFT.
[Release page](https://github.com/Ajmalpshaik/Heron-AI/releases/tag/v0.1.0).
