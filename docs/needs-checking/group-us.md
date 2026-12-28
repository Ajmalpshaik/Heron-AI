# Needs checking — Group US

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-12-27 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group US - duct, pipe and tray sizes, two reads that stop in time, and a room that is not enclosed, repaired on 2026-12-27 - PARTLY RUN ON REVIT 2024 (2026-12-27)

**Tracked as GitHub issue [#2441](https://github.com/Ajmalpshaik/Heron-AI/issues/2441) since 2026-12-27** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** each was seen on Revit 2024 on 2026-12-27, or found in the code beside one that was, and repaired the same day by a
session with no Revit. What ran since is at the end. **Nothing here is a proof.**

**What was checked without Revit:** the seven cards compile for Revit 2020 to 2027, and their own C# ran against a stand-in
model in the suites the rows name.

**Where:** a copy of one of Revit's own samples or a new scratch model, **never a real job model**. Revit 2024 first. **US5 to US8
are timings: each is the first call on a model that was only just opened.** A view Revit has drawn once answers at once, so a
second call shows nothing.

**How the calls are written:** each line of `values` is one `name=value`. `[ ]` is what to fill in from the model.

| ID | Do this | Pass looks like |
|---|---|---|
| **US1** | **The two lined ducts.** `revit_read` `MEASURE_MEP_VELOCITY` ([row 5b-2520](../fragment-issues/row-5b-2520.md)) with `maximumVelocity=15`: a 14"x4" and an 8" round duct, 25 mm of lining, 700 CFM. Read Lining Thickness in the duct's own properties too | 20.950 and 17.922 m/s, as Revit's own Velocity. Both in `overLimit` and `lined`, none in `disagrees`, and a finding with how many are lined |
| ~~**US2**~~ | **A whole sample.** The same on every duct, some lined and some not; then one lined flat oval duct | The lined ones agree with Revit. The figures of the others are what version 2 gave. If any is still in `disagrees`, one sentence says what that means |
| **US3** | **All lining.** The same on a duct whose lining is as thick as half its smaller side, if Revit makes one | No speed, the duct in `notMeasured`, and *NO FREE AREA* with its id and size |
| **US4** | **A size for a lined duct.** `revit_change` `AUTO_SIZE_MEP` ([row 5b-2521](../fragment-issues/row-5b-2521.md)) with `dry_run=true`, `targetVelocity=5`, width held, sizes 100 to 1200 every 50: the two ducts of US1, then two with no lining. Then for real on one lined duct, and read its Velocity in Revit | The 14"x4" goes to 300 high, free size 306x250, 4.3 m/s; the round one to 350, free size 300, 4.7 m/s; and it says that the size is the outside. The other two get the size and the words of version 2. Revit's own Velocity agrees with the reply |
| **US5** | **What is on every sheet, first time.** `revit_read` `LIST_VIEWS_ON_SHEET` ([row 5b-2523](../fragment-issues/row-5b-2523.md)) with nothing given, on a sample of 20 sheets or more. Write down the seconds | The whole answer, or *STOPPED* with the sheets left by name. Never *NOT ANSWERED*. Version 2 took 33.5 s on 26 sheets |
| **US6** | **Stopped early.** The model opened again, `timeLimitSeconds=5`; then nothing given; then `timeLimitSeconds=4` | Soon after 5 s: *STOPPED* first, `sheetsRead` and `sheetsNotRead` make all the sheets, `notRead` names each one left. Then every sheet, with version 2's counts. The last: the outcome line reads NOT ANSWERED, with *NOTHING was read* |
| ~~**US7**~~ | **One view on every sheet.** The model opened again, `viewName=[a view or a legend on a sheet]` | Its sheets and its box on each, every sheet counted as read, and quicker than US5 |
| **US8** | **Which views show it, first time.** `revit_read` `FIND_VIEWS_SHOWING_ELEMENT` ([row 5b-2524](../fragment-issues/row-5b-2524.md)) for 100 panels or more; the model opened again, with `timeLimitSeconds=5`. Write down the seconds | The same views and sheets as version 2 gave, which took 29.8 s. With 5: *STOPPED* first, `viewsNotAsked` filled, `nowhere` empty |
| ~~**US9**~~ | **A legend on two sheets.** The same for a text note inside that legend | `onSheets` holds both sheets |
| **US10** | **A room that holds nothing.** `revit_read` `FILTER_ELEMENTS_IN_ROOM` ([row 5b-2526](../fragment-issues/row-5b-2526.md)): a room placed where the walls do not close; a second room in one enclosure; an ordinary room with nothing in it | *NOT ENCLOSED*, with what to look at. *REDUNDANT*, another room already fills the walls. **Must not change:** no finding for the ordinary room |
| **US11** | **A tray size nobody lists.** `revit_change` `SET_MEP_SIZE` ([row 5b-2525](../fragment-issues/row-5b-2525.md)) on two cable trays, `width=310`, `height=0`, `diameter=0`; the same call again; then a width Cable Tray Settings > Size lists | KEPT, and one sentence: *2 cable tray(s) have a width of 310 mm, which Revit keeps, but 'Cable Tray Settings > Size' has no 310 mm size*, the nearest two and both ids. Again: NOTHING CHANGED, and the sentence is still there. **Must not** say it for the listed one |
| **US12** | **Every duct that carries air.** `revit_change` `AUTO_SIZE_MEP` ([row 5b-2527](../fragment-issues/row-5b-2527.md)) with `dry_run=true` on eight joined ducts that all have a flow, the call that gave 3 sized and 5 no flow. Then for real, and `MEASURE_MEP_VELOCITY` on the same eight | 8 sized, `noFlow` 0. Then the speeds Revit has are the ones the reply gave, once it has worked the system out again |
| ~~**US13**~~ | **Every pipe that carries water.** `revit_change` `AUTO_SIZE_PIPE` ([row 5b-2528](../fragment-issues/row-5b-2528.md)) with `dry_run=true` on several joined pipes that all have a flow, and one that has none | Every one with a flow sized, and only the last in `noFlow` |
| **US14** | **What can happen to the flow is said.** `revit_change` `SET_MEP_SIZE` ([row 5b-2529](../fragment-issues/row-5b-2529.md)) on one round supply duct with a flow; `AUTO_SIZE_MEP` on one duct; `SET_MEP_SIZE` on one pipe | On both ducts one finding: *Revit works the flow out again after this is kept, and for some sizes gives none. Read the flow before you size again; if it is gone, Undo brings it back.* **Must not** be there for the pipe |
| **US15** | **BY HAND, NO TOOL.** On a new copy: write down Flow of the ducts on both sides of a terminal box. Change Diameter of one round supply duct upstream of the box in Properties, to a size at which `SET_MEP_SIZE` loses the flow on that copy, such as 203 to 200. Read Flow of the same ducts again | Whether Revit loses the flow by itself. If it does, row 5b-2529 is Revit's own; if not, it is in how the tools write the size |

### Run on Revit 2024, 2026-12-27

By the parent session through Heron, on copies of Revit's own samples. The model was opened again for each timing.

| ID | Result |
|---|---|
| US1 | **PASS.** 20.950 and 17.922 m/s, both in `overLimit` and `lined`, `disagrees` 0, and the LINED finding. The Lining Thickness property was not read |
| US2 | **PASS, but for the oval.** 1,063 ducts, 259 with a flow and all 259 lined: `disagrees` 0, the furthest apart 2.6E-13. With the lining taken off three of them: 9.144, 4.287 and 1.808 m/s, the same as main's version 2. The lined oval: NOT RUN |
| US3 | **PASS.** Revit takes 51 mm of lining on 356x102: *NO FREE AREA* with its id, `notMeasured` 1, no speed |
| US4 | **PASS as a dry run,** at a3cdcf494, before the flows were read first. Lined: 356x102 to 356x300 at 4.3 m/s, lined 25 mm, free size 306x250, and the OUTSIDE sentence; a 203 round duct with 141.6 L/s to 250, free size 200, 4.5 m/s. No lining: 356x102 to 356x200 at 4.6 m/s, the words of version 2. The two ducts of US1 in one call: Revit itself would not keep it, as a duct 152 mm long would have turned round, and it was rolled back. A kept run: US12. Revit's own speed on a lined duct after one: NOT RUN, as those lost their flow |
| US5 | **PASS.** 23.8 s, where main took 33.5 s. 26 sheets, 44 views and 6 schedules, the findings of main |
| US6 | **PASS.** With a limit of 5: 6.2 s, *STOPPED* first, 7 sheets read and 19 not, each named. Then nothing given: 15.3 s, 26 sheets, the same counts. `timeLimitSeconds=4`: NOT ANSWERED, *NOTHING was read* |
| US7 | **PASS for a view.** One on sheet E100: 1.7 s. One on no sheet: 0.5 s, 26 sheets read, and it says that none of them holds it. A legend by name: NOT RUN |
| US8 | **PASS.** 200 panels: 24.1 s, where main took 29.8 s, 53 views asked, and the same counts as main; the list of each element was not compared. With a limit of 5: 5.8 s, *STOPPED* first, 44 in `viewsNotAsked`, `nowhere` empty |
| US9 | NOT RUN |
| US10 | **PASS.** The open room: 0 inside, 9 outside, *NOT ENCLOSED* and what to look at. A second room in one enclosure: *REDUNDANT*. An ordinary room: no finding |
| US11 | **PASS.** One tray, as the model has one. Width 310: KEPT, and the sentence with 300 and 450 mm as the nearest and the id. Again: NOTHING CHANGED, the sentence still there. Width 300: KEPT, no sentence |
| US12 | **PASS for the sizing.** The eight in one call: Revit rolled it back in its own words, two ducts would have turned round. The other six: 6 sized, `noFlow` 0, dry run and kept. After it Revit's speed on the first was the one in the reply, 4.6 m/s; the other five read NO FLOW, which is row 5b-2529 |
| US13 | **PASS as a dry run.** 8 pipes with a flow and 1 without: 8 sized, 1 in `noFlow`, no connector opened. Main gave the same text. What a kept run does to the flow of pipes: NOT RUN |
| US14 | **PASS as dry runs.** `SET_MEP_SIZE` on a round duct to 250: the sentence once. `AUTO_SIZE_MEP` on the same duct: once, the last line. `SET_MEP_SIZE` on a pipe, one size it had and one it had not: no such sentence. Before these words, a card that read the flow again after the last regeneration: `AUTO_SIZE_MEP` kept on six ducts of a new copy, 19 lost their flow and it saw none |
| US15 | NOT RUN |

### Run on Revit 2024, 2026-12-28, the night run

Main `a633f7717`, scratch models and Revit's own samples. Nothing is signed or
promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| US7 | **PASS**, complete: a legend asked by name, *is on 2 sheets*, both named | - |
| US9 | **PASS**: a text note inside that legend: both sheets in `onSheets` | - |
| US13 | **PASS**, and kept: 6 pipes sized for real on the plumbing sample, none of 24 lost its flow, the six read the same flow as before; then undone | - |

### Run on Revit 2024, 2026-12-28, thirteenth batch

Scratch models and copies of Revit's own samples. Each row names its commit. Nothing is signed
or promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| US2 | **PASS**, the lined flat oval (main `71d1ffeda`): an oval duct 500 x 250 with one diffuser reads 1.3695 m/s unlined and 1.8697 with 25 mm lining, both the same as Revit's own; the lined one is named, `disagrees` 0 | - |
