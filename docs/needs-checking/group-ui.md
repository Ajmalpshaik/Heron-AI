# Needs checking — Group UI

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-12-27 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group UI - pipe sizes, values by id, the shared parameter file, default types, pipe fluids and fabrication services of 2026-12-27 - NOT RUN

**Tracked as GitHub issue [#2345](https://github.com/Ajmalpshaik/Heron-AI/issues/2345) since 2026-12-27** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** four new tools and two wider ones, written with no Revit. The code compiles on every release, and
`tests/test_mep_setting_tools.py` runs the lines that need no Revit. **Nothing here has run in a model, and nothing here is a
proof.**

**Where:** **a new scratch model only, never a real job model.** Revit 2024 first; UI15 needs Revit 2020. UI2 and UI3 need a scratch
central file and two users. UI13 and UI14 need a fabrication configuration installed on the PC. UI6 to UI8 need **Admin** on, and change a
setting of Revit itself: write down the file Revit is on before, and put it back after.

| ID | Do this | Pass looks like |
|---|---|---|
| | *SET_MEP_SIZE version 3* (#2330) | |
| **UI1** | **A pipe size its segment does not list.** A copper pipe with no 47 mm size, diameter 47; then a size the segment lists; then a pipe whose type has two segments, a size only the second has | First: `sized` 0, the pipe is as it was, and the nearest sizes are named. The other two are set, with a wall thickness. **Must refuse:** width 0.4 and height 0.25 on a duct - metres typed for millimetres; nothing changes. |
| **UI2** | **What is joined to it.** A duct between two elbows with a tap along it, made smaller than the tap; and ducts, a tray and a conduit as version 2 sized them | Write down what Revit does with the tap. If a joint is lost, the reply names the duct and how many places it was joined at before and after. The others: version 2's answer. A duct in a model group beside one that is not: write down whether one is refused or both go back. **Must refuse:** in the scratch central file, a duct another user has borrowed; the one beside it is sized. |
| | *SET_PARAMETER_VALUES_BY_ID versions 13 and 14* (row 5b-2247 of #1995, #2192) | |
| **UI3** | **An id alone.** Two walls, a row of three for each - its id, Comments, Checked; then the same wall as a full row | Both are written, each named with its category, name and old value; the full row answers as version 12 did. **Must refuse, nothing written:** an id that is not there beside a good one; Type Comments on a wall; one id given twice; a wall another user has borrowed. |
| **UI4** | **A list value by its word.** A wall type's Function to *Interior*; a structural wall's Structural Usage to *Shear*; two types in one call | Properties shows the words, and nothing else on the type moved. One Undo takes it back. **Must refuse:** *Inside*, naming each choice, and the number 1; Function is as it was. |
| **UI5** | **A long call, as before.** A keyed call and a table of version 12's | **Must not change:** version 12's answer. |
| | *SET_SHARED_PARAMETER_FILE, new* (#2163) | |
| **UI6** | **Another file.** Revit on `A.txt`; ask for `B.txt` by its full path; then the same again; then `A.txt` as a dry run | Manage > Shared Parameters shows `B.txt`; the reply names both, and its groups and parameters. The second time says it was already set, and changes nothing. The dry run: write down whether it was refused or the setting moved - nothing rolls a setting of Revit back. |
| **UI7** | **What it must leave alone.** A path with no file; a text file that is no shared parameter file; a folder; a name with no folder | **Must refuse:** each in words, and the dialog still shows the old file. |
| **UI8** | **Does it last?** After UI6, close Revit and open it again | Write down which file it is on. Nobody knows yet. |
| | *SET_DEFAULT_TYPE, new* (#2223) | |
| **UI9** | **The type Revit starts with.** A duct type by name with `category=Round Duct`; one selected door; a text type; a railing type | The Duct, Door and Text tools each start with it, and nothing already drawn changed. The railing: write down what Revit does. |
| **UI10** | **What it must leave alone.** A name two families have; a name no type has; two walls of different types selected | **Must refuse:** each names the choices, and the default is as it was. |
| | *CREATE_PIPE_FLUID, new* (#2224) | |
| **UI11** | **THE UNITS, AND THE FIRST THING TO RUN.** `fluidName=Water copy copyFrom=Water`; then *Test fluid* with two rows - 10 °C, 3 mPa.s, 1040 kg/m³ and 20 °C, 2.5 mPa.s, 1035 kg/m³; then one more in `units=imperial` | *Water copy* shows Water's own numbers in Mechanical Settings > Fluids, and the reply says the same ones. *Test fluid* shows what was typed. **If a number differs, stop: the units are wrong.** |
| **UI12** | **What it must leave alone.** *Test fluid* again; one row with two numbers; a viscosity in Pa.s; a name and no numbers | **Must refuse:** each with its reason. No new fluid is there, not even an empty one. |
| | *LOAD_FABRICATION_SERVICES, new* (#2226) | |
| **UI13** | **Two services loaded, one unloaded.** A project whose fabrication configuration is chosen; two services by name; then one of them with `unload=true`; then one with `reloadFirst=true`, in a copy with parts drawn | MEP Fabrication Settings shows both under loaded services, then one. If Revit wants the configuration reloaded first, the reply says so and nothing changed. After the reload the parts are still joined; if it would disconnect any, the reply says how many and nothing was kept. |
| **UI14** | **What it must leave alone.** Unload a service with parts drawn in it; a name that is not in the configuration; a project with no configuration | **Must refuse:** each named with its reason. The parts are still joined. |
| | *Revit 2020* | |
| **UI15** | **The oldest release.** UI1, UI3 with an id alone, UI4's Function, UI6, UI9's duct type and UI11 once each on Revit 2020; UI13 there too, if a fabrication configuration for 2020 is installed | As on 2024. **Must refuse:** the pipe size, and Function *Inside*. |

Nothing here signs or promotes anything.
