# Needs checking — Group EK

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-10-17 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads it, so a row here is seen
> exactly as it was seen there.

## Group EK - up to 50 elements described fully in one read, by typed ids and inside a link: `REPORT_PARAMETER_INVENTORY` version 3 (2026-10-17)

**Tracked as GitHub issue [#982](https://github.com/Ajmalpshaik/Heron-AI/issues/982) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

Asked for by the owner on 2026-10-17: one read-only call that describes up to 50 elements fully. Version 2
([Group DI](group-di.md)) took only a selection or a chained set, had no cap - 535 elements came back as a
6.2 MB record (DI3) - and an id from a linked model found nothing.
[FRAGMENT-ISSUES row 5b-489](../fragment-issues/section-5b-rows-476-500.md).

**What was built - version 3 of the same capability, not a new one.** `elementIds` takes ids as Revit shows
them, matched as text in the model looked in; an id that names nothing lands in `missing` and the rest are
described. `linkName` looks the ids up inside a placed link's own document. The record holds the first 50
of N and adds, per element, the unique id, level (and which parameter gave it), owner view, workset in a
workshared model, curve length and a placed link's model title; per parameter, sorted by name, the
built-in name and the raw value in Revit's internal units. It stops at `maxChars` - 60000 when left out -
with a last line naming every element not written; `parameterFilter` keeps only the parameters asked
about.

**What is compiled and what is not run.** Compiled on all eight releases 2020 to 2027
(`tools/check-fragments-compile.py`, 2026-10-17). **None of it has run in Revit.** The binding of the four
new values left out - `elementIds` "none", `linkName` "host", `maxChars` "60000", `parameterFilter` "all" - is
the add-in's `absent:` rule from [Group EI](group-ei.md), which needs that add-in deployed.

**A TEST COPY, never a working model.** Copy Snowdon-scratch_ajmal.al and save it as *Heron Record WS.rvt*;
if Collaborate > Worksets says the copy is not workshared, enable worksets on the copy. Keep its placed
links loaded. Read the ids each row types with Manage > IDs of Selection, and for a linked element from the
linked file opened alone.

| # | Run | Look for |
|---|---|---|
| **EK1** | **The D-30 positive.** 50 MIXED ids typed in `elementIds`, nothing selected - 10 ducts in FloorPlan: M1, 10 pipes (10 more ducts if the model has no pipes), 10 walls, 10 mechanical equipment, 5 duct tags, 4 air terminals and the one placed link of your choice - with fullRecord, includeTypeParameters and includeTags true, sampleOnly false, maxChars 1000000. The selection-chain half is `tools/jobs/report-parameter-inventory-v3-2026-10-17.yaml` | header "50 element(s)" and "50 id(s) typed, 50 found", `missing` empty, no RECORD CUT line, and **every field filled where it applies**: a unique id on every block; a level - walls *from LevelId*, ducts and pipes *from RBS_START_LEVEL_PARAM*; a workset name; the duct tags' owner view by name, every model element *owner view: none*; a length in mm on the ducts, pipes and walls equal to Properties' Length; the link's *link document* title. Parameters sorted by name, each with its built-in name or `-` and a raw value |
| **EK2** | EK1's 50 ids with **maxChars left out** | the binding note *maxChars not given - "60000", the card's own default*; `record` no longer than 60000 characters, ending in *RECORD CUT AT THE 60000-CHARACTER BUDGET* naming the elements written whole, the one cut and every id not written; those ids asked for again come back, nothing before them repeated |
| ~~**EK3**~~ | 60 ids - EK1's and 10 more ducts — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | FIRST 50 OF 60 with the 51st id named as the next; the inventory in `findings` read from… |
| ~~**EK4**~~ | **The D-30 negative.** One real duct id, `999999999` and `abc` in `elementIds`; then three ids that name nothing; then the job file's negative - its selection with two unknown ids typed | `missing` holds `999999999` and *abc (not an id - digits only)* and the duct is still described whole; the three unknown alone give no ELEMENT block and *None of the 3 id(s) typed ...*; the job's negative describes nothing and says the selected elements were NOT read **STRUCK 2026-12-03 (R2, a cloud session, no Revit) - PASS recorded in this group (Revit 2024): the real duct described whole with 999999999 and abc in missing, and the three unknown ids gave no ELEMENT block; nothing was run again** |
| **EK5** | **The linked model.** Three structural framing ids from inside the placed *Snowdon Towers Sample Structural* link with `linkName` "Structural" | *read in '...Structural...' through the link* with its id; three framing blocks, each id the link's own, its level from the link, its location in the link's coordinates with *in this model's coordinates* beside it; *tags not read*; `missing` empty |
| **EK6** | EK5's ids **without** `linkName`; then `linkName` "ZZZNOTHINGHERE"; then the link unloaded in Manage Links | in the host each id lands in `missing` or names something that is not structural framing - the case version 3 exists for; no match names every placed link and leaves the three in `missing`; unloaded says *present but NOT LOADED* - never "nothing found" |
| ~~**EK7**~~ | `parameterFilter` "level, offset" on EK1's ids; then `maxChars` 100 — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | each parameter heading N kept of M, every kept line holding level or offset in its name… |
| **EK8** | 10 ducts selected and two other ids typed; then EK1's ids on a model that is not workshared | only the two typed are described, a finding saying the 10 selected were not read; no workset line anywhere and *worksets not shown - not a workshared model* |
| **EK9** | EK1 and EK5 once on **Revit 2020** and once on **2027** | the same answers. The members were read off the reference assemblies for every release and compiled, not run |
| **EK10** | Second route: Manage > Select by ID with each typed id, and Properties' Workset, Level and Length for it; for a linked id, the linked file opened alone | the element Revit selects is the one the block describes, and the three values agree |

**Ready to run (2026-12-09)** - J7, a cloud session, no Revit; nothing here was run. All on **Heron Record WS** (above), read only. `report-parameter-inventory` is PROVEN at version 3 on Revit 2020.

- **EK1** - chat. Read the 50 ids first (the mix the row names). Type: *"Give me the full record of elements <50 ids>, with type parameters and tags, not a sample, up to 1000000 characters."* **Pass:** "50 element(s)", "50 id(s) typed, 50 found", `missing` empty, no RECORD CUT line, every field the row lists filled. **Look hard at** the ducts' level source: the 2026-10-18 run saw *from LevelId*, the row expects *from RBS_START_LEVEL_PARAM* - write down which. **Fail:** an id missing, a field empty where it applies.
- **EK2** - the same sentence **without** "up to 1000000 characters". **Pass:** *maxChars not given - "60000"*; the record ends *RECORD CUT AT THE 60000-CHARACTER BUDGET* naming the ids not written; those ids asked again come back, none repeated.
- **EK5** - job file [`j7-ek-link-ids-revit2024-2026-12-09.yaml`](../../tools/jobs/j7-ek-link-ids-revit2024-2026-12-09.yaml), `--release 2024` (fill its 3 framing ids from inside the Structural link). J7 dry-run: `1 job(s): 1 WOULD RUN`. **Pass:** PASS - three framing blocks read *through the link*, each id the link's own, *tags not read*, `missing` empty; the negative (`linkName` ZZZNOTHINGHERE) describes nothing.
- **EK6** - chat. EK5's ids with no link named: *"Give me the record of elements <3 ids>."* **Pass:** each in `missing` or not structural framing. Then unload the Structural link (Manage Links) and ask EK5's sentence with *"in the Structural link"*. **Pass:** *present but NOT LOADED* - never "nothing found". Reload it after.
- **EK8** - chat. Select 10 ducts, then: *"Give me the record of elements <two other ids>."* **Pass:** only the two described, a finding saying the 10 selected were not read. The not-workshared half passed on 2026-10-18.
- **EK9** - EK5's job file with `--release 2027` on a 2027 copy (change `in:` if its title differs), and EK1's sentence on **2020** in the chat. **Pass:** the same answers as on 2024. EK5 and DI6 share the record name: run one per release, or `--replace`.
- **EK10** - your eyes. For three of EK1's ids: Manage > Select by ID, then Properties' Workset, Level and Length; for a linked id, the linked file opened alone. **Pass:** the element Revit selects is the one the block describes, and the three values agree. **Fail:** any differs.

### The 2026-10-18 run

**On the owner's laptop, 2026-10-18.** Revit 2024.3 session 63712, and for the rows marked 2027 Revit 2027.3
session 22024, both on add-in `0.1.0+48230c8c` - `main`, Debug, deployed 08:45 local by this run with
`tools/deploy-addin.ps1` for 2024, 2026 and 2027. Revit 2020 session 55496 belonged to another chat and ran
`ab77d5fb`; **nothing here ran on Revit 2020.** Models, all scratch copies in `%TEMP%\heron-work\safety-1018\models`:
*Heron Safety 2024* (Autodesk's `rme_basic_sample_project.rvt`, via the move-rails chat's *Rails-X2*; 21,562
elements at open), *Heron Guard B 2024* (a copy of *Rails-S*, the Dynamo sample) and *Heron Safety 2027* (Revit
2027's `Snowdon Towers Sample HVAC.rvt`, links unresolved; 9,813 elements). Changes, Admin and Publish on except
where a row says. **The owner pressed every Keep, Discard, Esc, X and Undo himself;** nothing answered a box for
him. Undo lists were read with UI Automation, read-only. Throwaway probe fragments were made in `brain/fragments/`
for the session and deleted by name at the end - none is committed.

*Heron Safety 2024* is not workshared and has no placed links, so EK5, EK6 and EK10's linked half could not be
arranged on it.

| # | Release | What was run and what came back | State |
|---|---|---|---|
| EK1 | 2024 | Not run as written (50 mixed ids with every option on would put the whole record into the chat). Seen in EK3: every block carries a unique id, a level with its source, an owner view, a location and a box; the ducts' level reads *from LevelId*, not *RBS_START_LEVEL_PARAM* as the row expects | **part** - the row's level source to look at |
| EK2 | 2024 | The binding note *maxChars not given - "60000", the card's own default* seen on every run that left it out; the 60000 cut not run | **part** |
| EK3 | 2024 | Selection path: 255 ducts → *"FIRST 50 OF 255; the 205 after them are not recorded, the next being id 401615"*. Typed: 54 ids (3 equipment, a kept duct and its system, 49 ducts) → *"FIRST 50 OF 54 ... the next being id 401413"*, 54 typed, 54 found, `missing` empty; equipment with point, rotation and facing, the duct system *"level: none - LevelId and the five level parameters are all empty"* | **PASS** |
| EK4 | 2024 | `891701, 999999999, abc`: the duct described whole (70 parameters sorted, length 8000 mm), `missing` = *abc (not an id - digits only)*, *999999999*. Three unknown ids: no ELEMENT block, *"None of the 3 id(s) typed ..."* | **PASS** |
| EK7 | 2024 | `parameterFilter` *level, offset*: *"6 kept of 70"*, every kept line holds level or offset in its name or built-in name. `maxChars` 100: *"raised to the least, 5000"*, and on 249 ducts *"RECORD CUT AT THE 5000-CHARACTER BUDGET: 6 of 50 element(s) written whole; element id 419059 cut after 4 of its 7 lines; not written: ids ..."* | **PASS** |
| EK8 | 2024 | *"worksets not shown - not a workshared model"*. The selected-and-typed half not arranged | **part** |
| EK9 | 2027 | 37 mechanical equipment through the selection path, cut at 5000; typed `1365188, 1366299, 999999999, abc` → two described, both bad ones in `missing`. EK5 not arrangeable; 2020 not run | **PASS** (EK1-type, 2027) |
| EK5, EK6, EK10 | - | No link, no workshared copy | **NOT RUN** |
