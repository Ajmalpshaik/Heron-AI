# Needs checking — Group UR

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-12-27 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group UR - refusals that say why, and counts that hold only what they say - PARTLY RUN ON REVIT 2024 (2026-12-27)

**Tracked as GitHub issue [#2425](https://github.com/Ajmalpshaik/Heron-AI/issues/2425) since 2026-12-27** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** each of these was seen in Revit 2024 on 2026-12-27 and repaired the same day with no Revit. What ran since is at
the end. **Nothing here is a proof.**

**Where:** a copy of Revit's own HVAC sample, or a new scratch model; **never a real job model.** Revit 2024 first.

**How the calls are written:** each line of `values` is one `name=value`. `[ ]` is what to fill in from the model.

| ID | Do this | Pass looks like |
|---|---|---|
| | *FIND_UNTAGGED_ELEMENTS version 3, and 4* ([row 5b-2501](../fragment-issues/row-5b-2501.md), [row 5b-2543](../fragment-issues/row-5b-2543.md)) | |
| ~~**UR1**~~ | **Every duct of the model, one plan.** Select all ducts of the model (`SELECT_BY_CATEGORY`), then `revit_read` `FIND_UNTAGGED_ELEMENTS`, `view=[a floor plan]`. Count the ducts that plan shows by hand, or with a selection in the view. Then the same with a plan of a level that has no ducts | `findings` reads *N shown in '[plan]' without a tag; M already tagged there; K not shown in this view and not counted*. N + M + K is every duct handed in, and N + M is what the plan shows. No `tags` line in the reply. **Must find nothing** on the empty plan: `remaining 0`, and every duct in `notShown` |
| **UR2** | **Rooms, spaces and the tag tool after it.** All spaces of the model, then the same call with a plan that shows some of them tagged; once more with the Spaces category turned off in that plan. Then `TAG_ELEMENTS_IN_VIEW` straight after UR1 | With the category on, the spaces that plan shows are counted: those of its own level, and a space of a level below whose height reaches the plan. None of another floor besides. With it off **none is counted**, as for ducts, and `findings` says *Turned off in '[plan]': Spaces*. The tag tool tags what UR1 left and nothing on another floor |
| | *SPLIT_MEP_RUN version 3* ([row 5b-2502](../fragment-issues/row-5b-2502.md)) | |
| **UR3** | One duct of known length selected: `revit_change` `SPLIT_MEP_RUN`, `distanceMm=[longer than it]`; then `distanceMm=0`; then `distanceMm=[its exact length]`; then half its length, and Undo. Then a wall and the duct together with half the length, and Undo | **Must refuse** the first three: REFUSED, and `findings` names the duct, its length in mm and the distance asked, each time for its own reason. The fourth is KEPT. The last splits the duct and says once that the wall is not a duct or a pipe |
| | *READ_SPACE_LOADS version 5* ([row 5b-2503](../fragment-issues/row-5b-2503.md)) | |
| ~~**UR4**~~ | **Loads never calculated.** Areas and Volumes on, all spaces: `revit_read` `READ_SPACE_LOADS`. Then set Area and Volume Computations to *Areas only* and ask again; Undo | One line, *All 67 spaces - NO LOAD: Heating and Cooling Loads have never been calculated here*, and not a word that volumes are off. With *Areas only*: one line that says so. **Must not** give a load of 0 as a figure in either |
| **UR5** | **A space with a load, and one that has none.** Calculate Heating and Cooling Loads (Analyze tab), ask again; then with one space whose Limit Offset gives it no height among them | The figures match each space's Properties, as version 4 gave them. The space with no height is named with *NO VOLUME* and the others are not touched by it |
| | *DUPLICATE_VIEWS version 6* ([row 5b-2504](../fragment-issues/row-5b-2504.md)) | |
| **UR6** | One duct selected: `revit_change` `DUPLICATE_VIEWS`, `duplicateOption=Duplicate`. Then a plan with `duplicateOption=copy`. Then a plan and the duct together with `duplicateOption=Duplicate`, and Undo | **Must refuse** the first two: REFUSED; the duct is named with its category and id as not a view, and the second gives the three ways there are. The third is KEPT: one copy, and the duct named |
| | *COUNT_BY_SPATIAL_CONTAINER version 7* ([row 5b-2505](../fragment-issues/row-5b-2505.md)) | |
| **UR7** | All air terminals, in a model where some spaces were given a zone and some were not: `revit_read` `COUNT_BY_SPATIAL_CONTAINER`, `containerKind=zone`; then `REPORT_HVAC_ZONES` with all spaces; then the first call with `containerKind=space` | Both say *in no zone of their own* of the same spaces, and what stands in them is in `unplaced`. The named zones count as before. No `boxCache`, `storeyCache` or `systemZonesIn` in the reply. By space, nothing has moved. **Must not** show a zone called *Default* |
| | *SELECT_BY_MEP_SYSTEM version 3* ([row 5b-2506](../fragment-issues/row-5b-2506.md)) | |
| **UR8** | `revit_read` `SELECT_BY_MEP_SYSTEM`, `matchOn=classification`, `systemText=Supply Air`; then `matchOn=type`; then `matchOn=system type`; then `matchOn=name`, `systemText=[one system's name]` | **Must refuse** the first: REFUSED, naming *classification*, and the words *name* and *type*. The second and third find the same elements, and the last one system alone, as version 2 did |
| | *CREATE_SHEETS version 8* ([row 5b-2507](../fragment-issues/row-5b-2507.md)) | |
| **UR9** | `revit_change` `CREATE_SHEETS`, `numbers=UR-01,UR-02`, `names=One,Two`, no `titleBlockName`; then `titleBlockName=[a name no title block has]`; then one of the names it listed; then the same call again; then Undo until the sheets are gone | **Must refuse** the first two: REFUSED, no sheet made, with the reason and the project's title blocks as *Family: Type*. The third makes two sheets. The fourth is REFUSED and names the sheet that holds each number |
| ~~**UR10**~~ | One number that is used and one that is free, with a title block that is there; Undo. Then a sheet selected, `numberSuffix=-COPY` and `titleBlockName=[any]`; Undo | One sheet is made and `refused` is empty; the other number is in `notCreated`. The copy is made, KEPT, with the note that its own title block was used |
| | *SET_MEP_INSULATION version 4* ([row 5b-2508](../fragment-issues/row-5b-2508.md)) | |
| ~~**UR11**~~ | Some flex ducts selected: `revit_change` `SET_MEP_INSULATION`, `insulationTypeId=[a pipe insulation type]`, `thicknessMm=25`. Then ducts and pipes together with the same type, and Undo. Then the ducts with a duct insulation type, and Undo | **Must refuse** the first: REFUSED, one sentence, *'Fiberglass' is a Pipe Insulation type; ducts take one of: Duct Wrap*, and not one line for each duct. The second insulates the pipes and says how many ducts were left. The third insulates the ducts; a flex duct Revit will not insulate is named with Revit's words |
| | *TAG_ELEMENTS_IN_VIEW version 9, and 10* ([row 5b-2500](../fragment-issues/row-5b-2500.md), [row 5b-2542](../fragment-issues/row-5b-2542.md)) | |
| **UR12** | **The plan that took 48.7 s.** A copy of the model as it was then: the plan with 152 ducts, `FIND_UNTAGGED_ELEMENTS` for it, and the 34 it leaves handed to `revit_change` `TAG_ELEMENTS_IN_VIEW`, `view=[the plan]`. Write down the seconds and the *It took* line. The same call again on the same 34, until it places nothing. Then Undo, and one duct by hand with Revit's own Tag by Category beside it | Either all 34 in one call, or *STOPPED IN TIME* with placed + not reached = 34 and the next call going on with the rest: **both are a pass**, and 34 are tagged at the end, none twice. The same type as version 8, each tag on its duct's middle. **Write down which part took the time** - reading, making, or the types: that is what no reading could settle. The last call **must place nothing**: NOTHING CHANGED, all 34 in `skipped` |
| **UR13** | **Stopping in time, and tags not shown.** The fullest plan there is, all ducts, pipes and terminals of it untagged and selected: the same call, then the same call again until `notReached` is empty. Then Duct Tags turned off in that plan, and the call again; turn them on. Then `FIND_UNTAGGED_ELEMENTS` for the plan. Then `leader=always` on untagged ducts | Each call ends before Heron's limit and is KEPT; `findings` says *STOPPED IN TIME* with both counts, and no element has two tags at the end. With Duct Tags off **nothing is placed**. The last **must refuse**, naming the word, as version 8 did |
| | *SET_STRUCTURAL_SETTINGS and SET_REINFORCEMENT_SETTINGS, words only* ([row 5b-2510](../fragment-issues/row-5b-2510.md), [row 5b-2511](../fragment-issues/row-5b-2511.md)) | |
| **UR14** | `revit_change` `SET_STRUCTURAL_SETTINGS`, `settings=beam/truss cutback=[the value its own answer gives]`; then `settings=beam/truss cutback=50`, and Undo; then `settings=no such setting=1` | NOTHING CHANGED, and the sentence that it is already so; then KEPT with `changed` 1; then **must refuse**: REFUSED, naming what it does know |
| **UR15** | `revit_change` `SET_REINFORCEMENT_SETTINGS`, `settings=rebar shape defines hooks=yes`, twice, then Undo of the first; then `settings=no such setting=1` | The first is KEPT with `changed` 1, unless it was yes already; the second is NOTHING CHANGED; the third **must refuse**: REFUSED, naming what it does know |
| | *CHECK_VALVE_ACCESSIBILITY and CHECK_EQUIPMENT_CLEARANCE version 4* ([row 5b-2512](../fragment-issues/row-5b-2512.md)) | |
| **UR16** | **The valves that gave no answer.** Revit's plumbing sample, `revit_read` `CHECK_VALVE_ACCESSIBILITY`, `envelope=300`, `maxReachHeight=1800`: the first 10 pipe accessories, then 30, then all 126. Then a model with ceilings, and one whose ceilings are in a link, `includeLinks=true` | 10 give *9 obstructed, 0 needing an access panel, 1 out of reach*; 30 give *29 obstructed, 0, 3 out of reach*; each valve's line is version 3's, the six named and the *and N more* included. All 126 are answered inside the limit. With ceilings the same valves need a panel as in version 3. **Must not** call a valve clear that version 3 called blocked |
| **UR17** | `revit_read` `CHECK_EQUIPMENT_CLEARANCE`, `frontClearance=1000`, `sideClearance=600`, `backClearance=600`, `topClearance=600`, on some units, one of them turned off the project axes, with version 3 and then version 4; then with `includeLinks=true` and a link | Every line the same both times, in less time. **Must not** call a unit clear that version 3 called blocked |
| | *What the view does not show, and tags it hides: TAG_ELEMENTS_IN_VIEW version 10, FIND_UNTAGGED_ELEMENTS version 4, PLACE_REINFORCEMENT_SYMBOLS version 3* ([row 5b-2542](../fragment-issues/row-5b-2542.md), [row 5b-2543](../fragment-issues/row-5b-2543.md), [row 5b-2544](../fragment-issues/row-5b-2544.md)) | |
| **UR18** | **Only what the plan shows.** All ducts of the model selected, `revit_change` `TAG_ELEMENTS_IN_VIEW`, `view=[a plan whose own ducts are untagged]`, again until `notReached` is empty, then once more. Then only ducts of another floor for that plan. Then two ducts for a 3D view that is not locked. Then two walls or doors of the plan's level among ducts of another floor. Then the rooms or spaces of that level, as before; and a dependent view of the plan, if there is one | Only ducts the plan shows get a tag, as many as `FIND_UNTAGGED_ELEMENTS` called untagged, less the vertical ones. `findings` says *N not shown in '[plan]', so not tagged there*, and N is the same in every call. The last of the first calls places nothing: NOTHING CHANGED. **Must refuse** the ducts of another floor: REFUSED, *None of the N element(s) given is shown*, no tag made, even where one of them still holds a tag version 9 put on it for that plan. **Must refuse** the 3D view: REFUSED, saying to lock it with *Save Orientation and Lock View*, in no code word. The walls or doors are tagged. **Write down** anything the plan does show that comes back in `notShown`: an assembly, a beam system and a reinforcement system are judged by their members, and that is a guess about what Revit lists for a view. Rooms and spaces are tagged as version 9 did |
| **UR19** | **A tag the plan hides.** In a plan with no view template, or one that leaves tags alone: some ducts tagged, then Duct Tags turned off there. `FIND_UNTAGGED_ELEMENTS` for the plan, then `TAG_ELEMENTS_IN_VIEW` on the same ducts; turn Duct Tags on again | Both count the same ducts as tagged, and both say *N of those already tagged carry a tag that '[plan]' does not show*. **Must not** place a second tag |
| ~~**UR20**~~ | **Reinforcement of another floor.** Group MN's scratch model, with one more area reinforcement on Level 2: `revit_change` `PLACE_REINFORCEMENT_SYMBOLS`, `view=Level 1`, on the one of Level 2 alone, then on both | **Must refuse** the first: REFUSED, no symbol. The second places one on Level 1's and holds the other in `notShown`. **Write down** whether a system whose bars are hidden in the plan still gets its symbol |

### Run on Revit 2024, 2026-12-27

By the parent session through Heron, on scratch copies of Revit's own HVAC and plumbing samples, at `aff522b4d`: TAG_ELEMENTS_IN_VIEW version 9
and FIND_UNTAGGED_ELEMENTS version 3. A check not named here has not run.

| ID | Result | Left |
|---|---|---|
| UR1 | **PASS.** All 1,063 ducts, one plan: 118 shown without a tag, 73 already tagged there, 872 not shown. 118 + 73 is the 191 the plan lists | a plan without ducts |
| UR2 | **Part, PASS.** 77 spaces: 3 shown without a tag, 15 tagged, 59 not shown; the plan lists 18. The 3 stand on the level below with their upper limit at the level above, so the plan does show them. The line above said *only the spaces of that plan's own level*, which was wrong, and is corrected. The tag tool after it: UR12 | the Spaces category turned off - the view template owned it |
| UR3 | **PASS.** 5000, 0 and 2349.5 on a duct of 2349.5 mm: each REFUSED for its own reason. 1000 split it and the halves were joined (dry run). A duct with an air terminal: the duct is split, the other named as an air terminal | |
| UR4 | **Part, PASS.** *All 76 spaces - NO LOAD: Heating and Cooling Loads have never been calculated here - areas and volumes are on*; the space that is not placed is named by itself | *Areas only* |
| UR5 | Not run: the loads were never calculated | all of it |
| UR6 | **PASS** | |
| UR7 | **PASS.** A `containerKind` it does not know still reads ANSWERED with a finding, not REFUSED | |
| UR8 | **PASS** | |
| UR9 | **PASS** | |
| UR10 | **Part, PASS.** One number used and one free: one sheet made, the other in `notCreated` with its reason, `refused` empty, KEPT | the copy with `numberSuffix`: the call did not have the sheet |
| UR11 | **Part, PASS.** A pipe type on 31 flex ducts: REFUSED in one sentence. A duct type insulates all 31 (dry run) | ducts and pipes together |
| UR12 | **PASS, on a fuller plan.** 191 ducts, none tagged. The first call placed 46 in 31.4 s, 122 not reached, 23 vertical: 191. Then 32, 30, 29, 29 and 2: six calls, 168 tags on 168 ducts, none with two. **The time is Revit's own making of the tag**, 0 s reading and 30 s making: about 0.65 s for each tag at first and 1.0 s later, in this model with links | one duct by hand beside it |
| UR13 | **Part, PASS.** Stopping in time as in UR12; `leader=always` REFUSED, nothing tagged. **And a FAULT:** handed all 1,063 ducts for the same plan, it kept 19 more tags on ducts of other floors, with 832 not reached and not a word about it - row 5b-2542, repaired in version 10, not run since | Duct Tags off (UR19); version 10 (UR18) |
| UR14 | **PASS.** 50 KEPT; again, NOTHING CHANGED with the sentence; a setting it does not know REFUSED, naming what it knows | |
| UR15 | **PASS.** It was yes already: NOTHING CHANGED twice; a setting it does not know REFUSED | |
| UR16 | **Part, PASS.** 10 valves 9 / 0 / 1 in 2.0 s, 30 valves 29 / 0 / 3 in 1.3 s, 100 valves 99 / 0 / 34 in 1.8 s, where version 3 was stopped at 50 s. The line of the valve compared is unchanged | all 126 in one call; a model with ceilings, and in a link |
| UR17 | **PASS.** 12 units: 4.9 s, now 1.5 s; with links 17.3 s, now 0.8 s; the whole text the same | |

### Run on Revit 2024, 2026-12-28

By the parent session through Heron, on a fresh scratch copy of Revit's own HVAC sample, at `3bebe18ca`: TAG_ELEMENTS_IN_VIEW version 10 and
FIND_UNTAGGED_ELEMENTS version 4; then what that run changed, at `576bc41ba`, and a scratch model for the rooms.

| ID | Result | Left |
|---|---|---|
| UR18 | **Part, PASS.** All 1,053 ducts and fittings for one plan: 862 not shown and not tagged. Four calls kept 34, 31, 24 and 23 tags, each stopped after 30 s and the next went on; 39 were tagged before, 23 are vertical, 17 not reached: 1,053 in all. In a picture of the plan the new tags are on ducts of this floor only. `FIND_UNTAGGED_ELEMENTS` agrees: 152 before, 87 after two calls, and 39 then 104 tagged. Two ducts for the plan of another floor: REFUSED, *None of the 2 element(s) given is shown*. A 3D view that is not locked: nothing tagged, but in Revit's code words. Repaired, and at `576bc41ba` REFUSED before the loop, saying *Save Orientation and Lock View* | the last call that places nothing; walls or doors; rooms and spaces; a dependent view; the members of an assembly, a beam system or a reinforcement system |
| UR2 | **The category off: PASS, after a FAULT.** A copy of the plan with its view template taken off. Spaces and Ducts on: 18 spaces without a tag, 49 not shown; 189 ducts without a tag, 2 tagged, 862 not shown. Both off: 0 ducts and 1,053 not shown, which is right, but 7 spaces still without a tag and 60 not shown - the 7 of the plan's own level. A category turned off is not shown now, for rooms, spaces, areas and zones as for ducts, and is named. At `576bc41ba`: spaces off, 0 without a tag, 67 not shown, *Turned off in ...: Spaces*; on again, 18 and 49 and no such line. Rooms on a plan of 32: 32 on, 0 off and named, 32 on again. `TAG_ELEMENTS_IN_VIEW` with the category off: REFUSED, *None of the 2 element(s) given is shown* | areas and zones |
| UR19 | **PASS,** at `576bc41ba`. Duct Tags off: `FIND_UNTAGGED_ELEMENTS` 0 without a tag, 2 tagged, *2 of those already tagged carry a tag that ... does not show*. The tag tool made none and said the same: NOTHING CHANGED | |
| UR20 | Not run | all of it |

Nothing here signs or promotes anything.

### Run on Revit 2024, main `e45a55ae7`, copies of Revit's own HVAC and plumbing samples

Nothing is signed or promoted.

| ID | Result | Left |
|---|---|---|
| UR1 | **PASS**, complete: in a plan without ducts, two types read *remaining 0* and 1053 ducts not shown | - |
| UR2 | **Part, PASS.** With HVAC Zones turned off the zone is not counted, and said | areas (the model had none) |
| UR10 | **PASS**, complete: a sheet with its title block copied and kept, and the reply says `any` was not used; a source without a title block refused; one used and one free: one made, the other in `notCreated` | - |
| UR11 | **PASS**, complete: pipes and a duct with a pipe type: 2 insulated, the duct left, types named; the other way round too; a duct alone refused | - |
| UR16 | **Part, PASS.** 126 valves in one call in 2.5 s; with `includeLinks=true`, 80 more blocked by the link, no linked ceiling over a valve | a host model with linked ceilings over valves |
| UR18 | **Part, PASS.** Tags in a dependent view and then none in its parent; spaces tagged on their own level; walls and ducts of two levels with what the view does not show named; a cropped plan that hides them all refused | walls or doors among other ducts; members of assemblies, beam systems and reinforcement |

### Run on Revit 2024, 2026-12-28, the night run

Main `a633f7717`, scratch models and Revit's own samples. Nothing is signed or
promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UR4 | **PASS**, complete: never calculated, one line for all 7 spaces and no word of volumes; *Areas only*, one line that says so; no 0 W given as a load | - |

### Run on Revit 2024, 2026-12-28, thirteenth batch

Scratch models and copies of Revit's own samples. Each row names its commit. Nothing is signed
or promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UR20 | **PASS**, complete (main `71d1ffeda`): the one of Level 2 alone in a Level 1 plan REFUSED, no symbol; both: one placed on Level 1's and the other in `notShown`; again none placed, *already shows one*, NOTHING CHANGED. **Written down:** with the bars hidden in the plan (Structural Rebar is hidden there) the system still gets its symbol; with the Structural Area Reinforcement category hidden it is REFUSED. A crop that leaves the slab out is REFUSED too | - |

### Run on Revit 2024, 2026-12-28, fifteenth batch

Scratch models and copies of Revit's own samples. Each row names its commit. Nothing is signed
or promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UR16 | **FAIL** on a host's ceiling, in version 3 too (main, commit not named): a ball valve at 3000 over a ceiling at 2700 reads *CEILING: none over it* and needs no panel: the ray goes up, and what hides a valve is a ceiling below it. A valve at 1200 under that ceiling also read none: the first 3D view is borrowed and does not show it. Being repaired | the ceiling over and under a valve, on the repair; a host model with linked ceilings over valves |

**Also found, being repaired.** A valve placed by `PLACE_ACCESSORY_ON_RUN` carries no Level (Elevation from Level 3000), so its height reads
*no level, not measured* and a schedule by level leaves it blank. And the tools that cast a ray borrow the first 3D view: one that does
not show the ceiling makes the answer *none* with nothing said - `CHECK_CEILING_COORDINATION` version 2, PROVEN, said *NO CEILING above it*
for a diffuser exactly in a ceiling.
