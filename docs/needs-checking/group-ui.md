# Needs checking — Group UI

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-12-27 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group UI - pipe sizes, values by id, the shared parameter file, default types, pipe fluids and fabrication services of 2026-12-27 - PARTLY RUN ON REVIT 2024 (2026-12-27)

**Tracked as GitHub issue [#2345](https://github.com/Ajmalpshaik/Heron-AI/issues/2345) since 2026-12-27** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** four new tools and two wider ones, written with no Revit. The code compiles on every release, and
`tests/test_mep_setting_tools.py` runs the lines that need no Revit. **What ran in Revit since is in the results below the
table; nothing here is a proof.**

**Where:** **a new scratch model only, never a real job model.** Revit 2024 first; UI15 needs Revit 2020. UI2 and UI3 need a scratch
central file and two users. UI13 and UI14 need a fabrication configuration installed on the PC. UI6 to UI8 need **Admin** on, and change a
setting of Revit itself: write down the file Revit is on before, and put it back after.

| ID | Do this | Pass looks like |
|---|---|---|
| | *SET_MEP_SIZE version 3* (#2330) | |
| ~~**UI1**~~ | **A pipe size its segment does not list.** A copper pipe with no 47 mm size, diameter 47; then a size the segment lists; then a pipe whose type has two segments, a size only the second has | First: `sized` 0, the pipe is as it was, and the nearest sizes are named. The other two are set, with a wall thickness. **Since the first run:** 9.5 on a segment that lists 9.525 puts 9.525 on the pipe and says so; a flexible pipe is set and the reply says nothing checked its size. **Must refuse:** width 0.4 and height 0.25 on a duct - metres typed for millimetres; nothing changes. |
| **UI2** | **What is joined to it.** A duct between two elbows with a tap along it, made smaller than the tap; and ducts, a tray and a conduit as version 2 sized them | Write down what Revit does with the tap. A pipe type with two segment rules by size: a pipe Revit leaves on the segment without the size is rolled back, with its fittings as they were, and the others of the call are still set. If a joint is lost, the reply names the duct and how many places it was joined at before and after. The others: version 2's answer. A duct in a model group beside one that is not: write down whether one is refused or both go back. **Must refuse:** in the scratch central file, a duct another user has borrowed; the one beside it is sized. |
| | *SET_PARAMETER_VALUES_BY_ID versions 13 and 14* (row 5b-2247 of #1995, #2192) | |
| **UI3** | **An id alone.** Two walls, a row of three for each - its id, Comments, Checked; then the same wall as a full row | Both are written, each named with its category, name and old value; the full row answers as version 12 did. A Comments value typed `50%25` is written as 50%, and the reply says so. **Must refuse, nothing written:** an id that is not there beside a good one; Type Comments on a wall; one id given twice; a wall another user has borrowed. |
| **UI4** | **A list value by its word.** A wall type's Function to *Interior*; a structural wall's Structural Usage to *Shear*; two types in one call | Properties shows the words, and nothing else on the type moved. One Undo takes it back. **Must refuse:** *Inside*, naming each choice, and the number 1; Function is as it was. |
| **UI5** | **A long call, as before.** A keyed call and a table of version 12's | **Must not change:** version 12's answer. |
| | *SET_SHARED_PARAMETER_FILE, new* (#2163) | |
| **UI6** | **Another file.** Revit on `A.txt`; ask for `B.txt` by its full path; then the same again; then `A.txt` as a dry run | Manage > Shared Parameters shows `B.txt`; the reply names both, and its groups and parameters. The second time says it was already set, and changes nothing. The dry run: write down whether it was refused or the setting moved - nothing rolls a setting of Revit back. |
| **UI7** | **What it must leave alone.** A path with no file; a text file that is no shared parameter file; a folder; a name with no folder | **Must refuse:** each in words, the outcome line says REFUSED, and the dialog still shows the old file. |
| **UI8** | **Does it last?** After UI6, close Revit and open it again | Write down which file it is on. Nobody knows yet. |
| | *SET_DEFAULT_TYPE, new* (#2223) | |
| **UI9** | **The type Revit starts with.** A duct type by name with `category=Round Duct`; one selected door; a text type; a railing type | **Today: rolled back, and the reply says so** ([row 5b-2413](../fragment-issues/row-5b-2413.md)): "it would become", never "is now", and the tools start with the old type. Once an add-in that can keep it is installed: the Duct, Door and Text tools each start with the new one, and nothing already drawn changed; write down whether Revit's Undo list has an entry for it, and what one Undo takes back. The railing: write down what Revit does. |
| ~~**UI10**~~ | **What it must leave alone.** A name two families have; a name no type has; two walls of different types selected; the id of a wall type with `category=Pipes` | **Must refuse:** each names the choices, and the default is as it was. |
| | *CREATE_PIPE_FLUID, new* (#2224) | |
| **UI11** | **THE UNITS, AND THE FIRST THING TO RUN.** `fluidName=Water copy copyFrom=Water`; then *Test fluid* with two rows - 10 °C, 3 mPa.s, 1040 kg/m³ and 20 °C, 2.5 mPa.s, 1035 kg/m³; then one more in `units=imperial` | *Water copy* shows Water's own numbers in Mechanical Settings > Fluids, and the reply says the same ones. *Test fluid* shows what was typed. The rows of zeros in Revit's own glycol tables do not stop it; a copy of such a glycol counts them. **If a number differs, stop: the units are wrong.** |
| ~~**UI12**~~ | **What it must leave alone.** *Test fluid* again; one row with two numbers; a viscosity in Pa.s (0.003 at 1040 kg/m³); 68, 1.0, 62.4 with no units given; a copy of a fluid that is not there; a name and no numbers | **Must refuse:** each with its own reason, never one about a glycol. No new fluid is there, not even an empty one. |
| | *LOAD_FABRICATION_SERVICES, new* (#2226) | |
| **UI13** | **Two services loaded, one unloaded.** A project whose fabrication configuration is chosen; two services by name; then one of them with `unload=true`; then one with `reloadFirst=true`, in a copy with parts drawn | MEP Fabrication Settings shows both under loaded services, then one. If Revit wants the configuration reloaded first, the reply says so and nothing changed. After the reload the parts are still joined; if it would disconnect any, the reply says how many and nothing was kept. **Three things nobody knows, to write down:** whether Revit counts any element as changed for a service load - if none, Heron rolls it back as it does a default type; whether a reload that was rolled back is really undone in MEP Fabrication Settings; and whether a service just added to the source is found with `reloadFirst` and not without. |
| **UI14** | **What it must leave alone.** Unload a service with parts drawn in it; a name that is not in the configuration; a project with no configuration | **Must refuse:** each named with its reason. The parts are still joined. |
| | *REPORT_FABRICATION_SETUP version 3* | |
| **UI16** | **A project with no configuration.** The report, with nothing chosen in MEP Fabrication Settings; then with one chosen | First: it answers that none is chosen and where to choose one, with no error of Revit's. Then: version 2's answer. |
| | *Revit 2020* | |
| **UI15** | **The oldest release.** UI1, UI3 with an id alone, UI4's Function, UI6, UI9's duct type and UI11 once each on Revit 2020; UI13 there too, if a fabrication configuration for 2020 is installed | As on 2024. **Must refuse:** the pipe size, and Function *Inside*. |

### What ran on Revit 2024, 2026-12-27

Run by an AI session through Heron at `f7b5dc643`, in a new scratch project made from Autodesk's
*Default-Multi-Discipline_Metric* template. The repairs named here were made after it; what
ran of them is in the second table.

| Check | What happened | Still owed |
|---|---|---|
| UI1 | **Part, PASS.** 47 mm on copper was refused, with 40 and 50 as the nearest and the second segment named; 50 was set; 0.05 and 0.4 x 0.25 were refused as metres; a duct and a round duct were set | a size only the second segment has; the segment's own number written for a rounded one; a flexible pipe |
| UI2 | **Part, PASS.** A duct with an elbow at its end and a 400x300 branch on it was made 300x200 and put back to 600x400. Both were kept. Revit deleted and made fittings itself, 2 and 2, then 2 and 1, and no lost joint was reported | tray, conduit, a model group, a borrowed duct, a pipe that is rolled back |
| UI3 | **Part, PASS.** Two walls by id alone. An unknown id beside a good one, Type Comments, and one id twice: nothing was written. The outcome line there says NOTHING CHANGED and not REFUSED: a refusal of one row is in the list of rows, which the outcome word does not read | a borrowed wall; the full row beside it; a percent code |
| UI4 | **PASS.** Function to Interior and to Exterior, two types in one call, Structural Usage from Bearing to Shear. *Inside* and 1 were refused with the six choices | - |
| UI5 | NOT RUN | all of it |
| UI6 | NOT RUN, on purpose: the setting on that PC belongs to the owner's own work | all of it |
| UI7 | **Part, PASS.** All four were refused in words and the old file stayed set. **The outcome line said KEPT.** Repaired: it reads REFUSED now | the outcome word again |
| UI8 | NOT RUN | all of it |
| UI9 | **FAIL.** The reply said the default was *Oval Duct: Default* and is now *Round Duct: Taps*, and Heron rolled it back, because Revit counts no element for a default type. The same for a wall type. The words are repaired; keeping it is [row 5b-2413](../fragment-issues/row-5b-2413.md), the owner's to decide | all of it, after that decision |
| UI10 | **PASS.** Three types with one name, a name no type has, two walls of different types | an id of another category |
| UI11 | **FAIL.** Refused in every project from this template: a row of zeros in Revit's *Propylene Glycol - 10* was taken for wrong units. Repaired: such rows are passed over | all of it |
| UI12 | **FAIL.** Every refusal gave the sentence about that glycol and not its own reason. Repaired: what was asked is refused first | all of it |
| UI13 | NOT RUN: no fabrication configuration there | all of it |
| UI14 | **Part, PASS.** A project with no configuration was refused | a service with parts drawn in it; a name that is not there |
| UI15 | NOT RUN | all of it |
| UI16 | **FAIL, version 2.** It stopped with Revit's own *No configuration loaded yet.* and the outcome NOT ANSWERED. Repaired in version 3 | all of it |

### The repairs, run on Revit 2024 the same day

By the parent session through Heron, at `3ab97db35`, in a scratch model. Where a check is in both tables, what is owed is
what this one says.

| Check | What happened | Still owed |
|---|---|---|
| UI1 | **Part, PASS again.** 47 mm refused, with 40 and 50 as the nearest and the type's other segment named; 50 was so already; 65 set | 9.5 written as 9.525; a flexible pipe; a size only the second segment has; a pipe that is rolled back |
| UI7 | **Part, PASS.** A path with no file and a text file that is none each read REFUSED | the outcome line for a folder and for a bare name |
| UI9 | **The words, PASS.** On *Round Duct*: *It would become*, *HERON CANNOT KEEP IT YET*, rolled back, the default as before. A name that is not there was refused | keeping it, and the rest of the row, after [row 5b-2413](../fragment-issues/row-5b-2413.md) is decided |
| UI11 | **Part, PASS.** A copy of Water has its 13 temperatures and Water's own numbers. 10 °C, 3 cP, 1040 and 20 °C, 2.5 cP, 1035 were read back as typed, then 30 °C was added to that fluid. In imperial, 50 °F, 1.307 cP and 62.4 lb/ft³ were read back | a look at the Mechanical Settings dialog: what was read back came through Heron; a copy of a glycol with rows of zeros |
| UI12 | **Part, PASS.** A name in use, a row of two numbers, 0.003, a name with no numbers, and a copy of a fluid that is not there: each REFUSED with its own reason, none about a glycol | 68, 1.0, 62.4 with no units given |
| UI14 | **Part, PASS again.** With no configuration it answered in words | as above |
| UI16 | **First half, PASS.** With no configuration the report answers in words | the same report with one chosen |

Nothing here signs or promotes anything.

### Later run on Revit 2024, 2026-12-27 (evening)

Main `7e257f02e` (UI2: or `71e31e6d1`), scratch projects. No proof: nothing is signed or promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UI1 | **Part, PASS.** 9.5 mm on a Steel Sch 40 segment was refused, with 15 named as the nearest | 9.5 written as 9.525 - NOT RUN |
| UI2 | **Part, FAIL.** A tray at 450 and a conduit at 53 were set and kept; **a conduit at 40 was kept, which is not a trade size** - being repaired in another session. A grouped duct and a free one were both sized. A 600x400 main made 250x150 under a 300x200 tap: the tap stayed and Revit added a transition at the elbow; going back removed it, no joint lost | the conduit size again after the repair; a pipe type with two segments, a borrowed duct |
| UI3 | **Part.** A value typed `50%25` is read as *50%*, and the reply says so. The row itself was refused, because the wall was in a group | the value written on a wall |
| UI7 | **PASS**, the two left: a folder and a bare name each read REFUSED | - |
| UI10 | **NOT RUN** as the row means it: only an id of another category was tried | the row |

### Later run on Revit 2024, 2026-12-28 (ninth batch)

Cards as on main `f8e4d65a5`, scratch models made for the test. Nothing is
signed or promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UI1 | **Part, PASS.** 47 mm refused with 40 and 50, the pipe stays; 0.4 x 0.25 on a duct refused | 9.5 written as 9.525; a flexible pipe; a size only the second segment has |
| UI2 | **Part, PASS**, the conduit after the repair: a 200 x 100 tray and a 53 conduit set; conduit 40 refused with 35 and 41 | a pipe type with two segment rules, a borrowed duct, a pipe that is rolled back |
| UI12 | **PASS.** All seven: made with two rows; the same name again, two numbers, a viscosity in Pa.s, 68, 1.0, 62.4 with no units, a copy of a fluid that is not there (it lists the fluids) and a name alone: each refused with its own reason | - |

### Later run on Revit 2024, 2026-12-28 (tenth batch)

Main `da5dcaaa2`, scratch models made for the tests. Nothing is signed or
promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UI1 | **PASS**, complete: 9.5 not listed is refused naming the nearest; 9.525 in the second segment is given as 9.525 and said; 47 refused; a flexible pipe set to 33, with no list to check, and said | - |
| UI2 | **Part, PASS.** A type with two segment rules: 9.5 and 25 go to the right segment; 15.875 rolled back, *holds 25 mm, as before*, nearest 15 and 20 | a borrowed duct |

### Run on Revit 2024, 2026-12-28, the night run

Main `a633f7717`, scratch models and Revit's own samples. Nothing is signed or
promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UI10 | **PASS**, complete: a name nobody has, an id of another category, a name several types have, two walls of two types: each refused, naming the choices | - |

### Run on Revit 2024, 2026-12-28, fourteenth batch

Scratch models and copies of Revit's own samples. Each row names its commit. Nothing is signed
or promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UI10 | **PASS** again (main, commit not named): the four refusals | - |

### Run on Revit 2024, 2026-12-28, fifteenth batch

Scratch models and copies of Revit's own samples. Each row names its commit. Nothing is signed
or promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UI14 | **Part, PASS** again (main `c907bd094`): with no configuration, load and unload are both REFUSED with where to choose one | a service with parts drawn in it; a name that is not there |
| UI16 | **Part, PASS**, the first half again (main `c907bd094`): with none chosen the report says so and where to choose one | the same report with one chosen |
