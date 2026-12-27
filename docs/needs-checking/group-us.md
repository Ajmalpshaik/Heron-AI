# Needs checking — Group US

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-12-27 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group US - lined ducts, two reads that stop in time, and a room that is not enclosed, repaired on 2026-12-27 - BUILT, NOT RUN

**Tracked as GitHub issue [#2441](https://github.com/Ajmalpshaik/Heron-AI/issues/2441) since 2026-12-27** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** each was seen on Revit 2024 on 2026-12-27, or found in the code beside one that was, and repaired the same day by a
session with no Revit. **Nothing here is a proof.**

**What has been checked, and where:** without Revit only. The five cards compile for Revit 2020 to 2027, and their own C# ran
against a stand-in model in the three suites the rows name.

**Where:** a copy of one of Revit's own samples or a new scratch model, **never a real job model**. Revit 2024 first. **US5 to US8
are timings: each is the first call on a model that was only just opened.** A view Revit has drawn once answers at once, so a
second call shows nothing.

**How the calls are written:** each line of `values` is one `name=value`. `[ ]` is what to fill in from the model.

| ID | Do this | Pass looks like |
|---|---|---|
| **US1** | **The two lined ducts.** `revit_read` `MEASURE_MEP_VELOCITY` ([row 5b-2520](../fragment-issues/row-5b-2520.md)) with `maximumVelocity=15`: a 14"x4" and an 8" round duct, 25 mm of lining, 700 CFM. Read Lining Thickness in the duct's own properties too | 20.950 and 17.922 m/s, as Revit's own Velocity. Both in `overLimit` and `lined`, none in `disagrees`, and a finding with how many are lined |
| **US2** | **A whole sample.** The same on every duct, some lined and some not; then one lined flat oval duct | The lined ones agree with Revit. The figures of the others are what version 2 gave. If any is still in `disagrees`, one sentence says what that means |
| **US3** | **All lining.** The same on a duct whose lining is as thick as half its smaller side, if Revit makes one | No speed, the duct in `notMeasured`, and *NO FREE AREA* with its id and size |
| **US4** | **A size for a lined duct.** `revit_change` `AUTO_SIZE_MEP` ([row 5b-2521](../fragment-issues/row-5b-2521.md)) with `dry_run=true`, `targetVelocity=5`, width held, sizes 100 to 1200 every 50: the two ducts of US1, then two with no lining. Then for real on one lined duct, and read its Velocity in Revit | The 14"x4" goes to 300 high, free size 306x250, 4.3 m/s; the round one to 350, free size 300, 4.7 m/s; and it says that the size is the outside. The other two get the size and the words of version 2. Revit's own Velocity agrees with the reply |
| **US5** | **What is on every sheet, first time.** `revit_read` `LIST_VIEWS_ON_SHEET` ([row 5b-2523](../fragment-issues/row-5b-2523.md)) with nothing given, on a sample of 20 sheets or more. Write down the seconds | The whole answer, or *STOPPED* with the sheets left by name. Never *NOT ANSWERED*. Version 2 took 33.5 s on 26 sheets |
| **US6** | **Stopped early.** The model opened again, `timeLimitSeconds=5`; then nothing given; then `timeLimitSeconds=4` | Soon after 5 s: *STOPPED* first, `sheetsRead` and `sheetsNotRead` make all the sheets, `notRead` names each one left. Then every sheet, with version 2's counts. **Must refuse** the last: *NOTHING was read* |
| **US7** | **One view on every sheet.** The model opened again, `viewName=[a view or a legend on a sheet]` | Its sheets and its box on each, every sheet counted as read, and quicker than US5 |
| **US8** | **Which views show it, first time.** `revit_read` `FIND_VIEWS_SHOWING_ELEMENT` ([row 5b-2524](../fragment-issues/row-5b-2524.md)) for 100 panels or more; the model opened again, with `timeLimitSeconds=5`. Write down the seconds | The same views and sheets as version 2 gave, which took 29.8 s. With 5: *STOPPED* first, `viewsNotAsked` filled, `nowhere` empty |
| **US9** | **A legend on two sheets.** The same for a text note inside that legend | `onSheets` holds both sheets |
| **US10** | **A room that holds nothing.** `revit_read` `FILTER_ELEMENTS_IN_ROOM` ([row 5b-2526](../fragment-issues/row-5b-2526.md)): a room placed where the walls do not close; a second room in one enclosure; an ordinary room with nothing in it | *NOT ENCLOSED*, with what to look at. *REDUNDANT*, another room already fills the walls. **Must not change:** no finding for the ordinary room |
