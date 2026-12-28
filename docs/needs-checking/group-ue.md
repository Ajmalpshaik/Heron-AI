# Needs checking — Group UE

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-12-26 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group UE - what the last repairs of 2026-12-26 changed in Heron's replies, windows and tools - PARTLY RUN ON REVIT 2024 (2026-12-27)

**Tracked as GitHub issue [#2291](https://github.com/Ajmalpshaik/Heron-AI/issues/2291) since 2026-12-26** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** pull requests [#2270](https://github.com/Ajmalpshaik/Heron-AI/pull/2270), [#2281](https://github.com/Ajmalpshaik/Heron-AI/pull/2281),
[#2284](https://github.com/Ajmalpshaik/Heron-AI/pull/2284), [#2285](https://github.com/Ajmalpshaik/Heron-AI/pull/2285), [#2286](https://github.com/Ajmalpshaik/Heron-AI/pull/2286),
[#2293](https://github.com/Ajmalpshaik/Heron-AI/pull/2293), [#2294](https://github.com/Ajmalpshaik/Heron-AI/pull/2294),
[#2296](https://github.com/Ajmalpshaik/Heron-AI/pull/2296), [#2299](https://github.com/Ajmalpshaik/Heron-AI/pull/2299), [#2301](https://github.com/Ajmalpshaik/Heron-AI/pull/2301),
[#2302](https://github.com/Ajmalpshaik/Heron-AI/pull/2302), [#2307](https://github.com/Ajmalpshaik/Heron-AI/pull/2307), [#2311](https://github.com/Ajmalpshaik/Heron-AI/pull/2311), [#2312](https://github.com/Ajmalpshaik/Heron-AI/pull/2312), [#2317](https://github.com/Ajmalpshaik/Heron-AI/pull/2317) and [#2319](https://github.com/Ajmalpshaik/Heron-AI/pull/2319) were merged after [Group UC](group-uc.md) was written. What they changed in a check that
is already in Group UC is in that row: UC7, UC8, UC28, UC30, UC37, UC41 and UC76.

**What has been checked, and where:** without Revit only. The code compiles, the suites named in the rows run its rules, and the
windows were drawn on Windows outside Revit. **What ran in Revit since is in the
results below the table; nothing here is a proof.**

**Where:** the owner's PC with this add-in installed, **a new scratch model or a copy of a sample, never a real job model**. Revit 2024
first. UE19 to UE24 name the release they need, and the test files are made for them. UE10 to UE13 also on one of 2025 to 2027, where that release is there. UE7 needs a test PC whose policy holds
Changes off. [Group UB](group-ub.md) comes before any delete.

**Which add-in, since 2026-12-27.** The one built from main `9c8ab8b09` is installed on the owner's PC, on Revit 2020, 2024,
2026 and 2027. UE46 to UE49 need a newer one, built after pull request [#2317](https://github.com/Ajmalpshaik/Heron-AI/pull/2317).
What is left of UE35, and the second half of UE40, now need an older add-in put back first, or a test PC that has one. They wait for that.

| ID | Do this | Pass looks like |
|---|---|---|
| | *What Heron says in the chat* | |
| **UE1** | **A search that refuses.** `revit_read` `SELECT_BY_PARAMETER_VALUE` with `matchMode=exactly`; then with `matchMode=equals` and a value nothing has | First: REFUSED, with the reason. Second: ANSWERED, 0 found - a search that ran and found nothing is no refusal. |
| ~~**UE2**~~ | **A big delete.** On a scratch model delete more than 100 elements in one go, one of which Revit refuses. Then `heron_run_record` on that run | 100 lines, then *and N more* and where they are. The record lists every one. The refused one is in the reply in full. |
| **UE3** | **A room's number.** A Space whose number is also in its name: the load report, its 3D view and its page in the Companion | The number is there once in each. |
| | *Heron's windows* | |
| **UE4** | **Bridge Status on a small screen**: at 200 per cent, then at 100 per cent | 200: the whole window is on the screen, the middle scrolls with the wheel and with Page Down, the buttons are always in sight. 100: no scroll bar. |
| **UE5** | **The keyboard.** In Settings and in *Turn Changes on?*, press Tab from button to button | A ring shows which button is next, and both windows open in the middle of Revit. **Must refuse:** Enter, pressed as soon as the question opens, does not turn Changes on. |
| **UE6** | **A connection that fails.** Bridge Status, Connect, with something that makes it fail | The whole reason is there, wrapped, and still there after 10 seconds. The next press takes it away. |
| **UE7** | **A switch the office holds off.** Press Changes in Settings on a PC whose policy holds it off; then on one without | *Held off on this PC by its administrator.* No question opens, and Changes stays OFF. Without the policy the question opens. |
| **UE8** | **A command saved again while it is open.** Open a saved command and type a value. The chat saves the same command with one more question. Then it is saved with nothing changed | The new question appears, the typed value stays, and Run uses both. Saved unchanged: the typing is not disturbed. |
| **UE9** | **Narrow panes.** Dock Commands and Activity as narrow as they go | The words beside CHANGES wrap, the scroll bar is thin, and Select, Zoom and Undo show the ring. |
| | *A tool that says no* | |
| **UE10** | **Find Duplicates with a tolerance of 600 mm.** Then `CREATE_MEP_RUNS` with a round duct type and a run of one point, `d250: 0,0,2700` ([row 5b-2374](../fragment-issues/row-5b-2374.md)) | *refused: ...* in the tool's own words, the banner *The tool refused - see the chat*, nothing kept, and the gap report counts it as declined, not as a crash. The same for the run: it names run 1, says that a run needs at least two points, and nothing is drawn. |
| ~~**UE11**~~ | **A real crash.** A small tool of your own that divides by zero | **Must not change:** it still says *threw while running*, and the gap report counts it. |
| **UE12** | **A tool that presses a button.** A small tool that looks up Revit's `ID_VIEW_ZOOM_FIT` and posts it; then the same with the id of the Heron button | First: it runs. **Must refuse:** the second is refused before anything is pressed, and nothing connects. |
| **UE13** | **Heron's own Undo**, and `open-render-dialog` | Both work as before. |
| | *Tools* | |
| **UE14** | **Find Duplicates, two alike pipes** on one line, nothing connected and no tag. The same with ducts, flex, cable tray, conduit and fabrication parts. Then give the extra one a tag, insulation or a connected end | One extra, and no *LOOK AT THESE EXTRAS FIRST*. **Must still speak:** the tag, the insulation or the connected end is named. |
| **UE15** | **Mirror with the same point twice**; then with the second point 3000 mm straight above the first; then with two different points | The first two: *NOTHING WAS MIRRORED*, and nothing changed. The third mirrors as before. |
| **UE16** | **A last corner that is nearly the first.** `CREATE_FAMILY_FORMS`: `kind=extrusion workPlane=Ref. Level profile=0,0; 100,0; 100,50; 0,50; 0.5,0 startMm=0 endMm=10 solid=true`; then with the last corner 0,0. The same two shapes with `DRAW_FAMILY_FILLED_REGION`, `DRAW_FAMILY_DETAIL_LINES` and `DRAW_FAMILY_SYMBOLIC_LINES`, and with `CREATE_OPENING` in a project | One form, and *0.5 mm from the first corner*. With 0,0 nothing is said of it. **Must refuse:** `profile=0,0; 100,0; 0.5,0`, in the first two tools. |
| ~~**UE17**~~ | **`SET_ROOM_LIMITS`.** A room on Level 2, asked for an upper limit of Level 1 and offset 0 | Changed 0, the room is in `topBelowFloor`, and its values are as they were. |
| **UE18** | **Words that name more than is selected.** With one wall selected, type *attach these walls to that roof*; then *attach all walls to the roof* | First: only that wall. **Must refuse:** the second starts nothing by itself. |
| | *Which model an answer comes from* | |
| **UE19** | **Two open projects of one name** ([row 5b-2377](../fragment-issues/row-5b-2377.md)). *Revit 2020 to 2023.* `Tower.rvt` in folder A and `Tower.rvt` in folder B, with different sheets. In a chat that works on A, ask for sheets, views, levels, rooms, schedules, systems, parameters, families, groups, links, worksets, phases, annotation, CAD imports and the export check, first with A in front, then with B in front. Then Select by Category, the same two ways | Every list is A's, with A in front and with B in front ([row 5b-2389](../fragment-issues/row-5b-2389.md)). With B in front, views and phases say that this model is not the one in front and give no active view. Select by Category with A in front selects in A. **Must refuse:** Select by Category with B in front - nothing is selected, B's own selection is as it was, the window does not change, and it says to bring the other one to the front. Then close A and ask for sheets: refused with *No open model saved at*. |
| **UE20** | **Two families of one name.** *Any release.* `Panel.rfa` from two folders, both open: parameters and views | The one the chat works on answers, also when the other one is in front. **Must refuse:** both reads, when the one the chat works on is closed. |
| **UE21** | **A model without a file, and a detached one.** *Revit 2020.* Two list reads on each. Save the first one under the same name and read again | Every read answers, also with a model of another name in front. **Must refuse:** a read after the model is closed, with another one in front. |
| **UE22** | **A cloud model, and a central model with a local copy.** *One of 2020 to 2023, and 2024.* Read, synchronise by hand, read again | Both reads answer, also with another model in front. Write down the path Heron gives. **Must refuse:** Select by Category with another model in front. |
| **UE23** | **A Save As by hand in the middle of a chat, and a path in other capitals.** *Revit 2020:* save under the same name in another folder, then read; and open the file again through a path typed in other capitals, then read. *Revit 2024:* a new chat that has only read lists; save under a new name, read, then ask for a change | Other capitals: it answers. 2024: the read answers. **Must refuse:** 2020, the read after Save As; 2024, the change, with *No open model saved at* and nothing changed. In both, *use this model* clears it. |
| **UE24** | **A saved file and a model never saved, of one title** ([row 5b-2390](../fragment-issues/row-5b-2390.md)). *One of 2020 to 2023, and once with a family.* The chat works on the saved file; bring the other one to the front and read | The read is the saved file's. **Must refuse:** the read once the saved file is closed, with the offer to say *use this model*. What a chat on a model never saved does after its first save is UE44. |
| | *What Heron says while Revit works* | |
| **UE25** | **A slow delete** ([row 5b-2376](../fragment-issues/row-5b-2376.md)). Ask to Delete on, a short waiting time, and a delete that takes Revit longer than that. Press Delete in time. Again, and leave the box open past the wait, then press Delete | First: *You pressed Delete in Revit*, and it is *NOT KNOWN YET* whether they are deleted, with the run's id; `heron_run_record` says later how it ended. **Must refuse:** the box left open: *NOTHING IS DELETED*, and nothing is, whatever is pressed after. |
| **UE26** | **The same with Close without saving and with Keep** | The same words, for that button. **Must not:** a Discard or Esc is never told as a yes. |
| **UE27** | **A second change while the first is busy** ([row 5b-2392](../fragment-issues/row-5b-2392.md)). Press Delete on a slow delete and send another change at once. Again, with the box still open | First: *still carrying out your last answer (Delete)*. With the box open: *Answer that box first*. **Must refuse:** the second change is not sent, in both. |
| **UE28** | **A click in Revit** ([row 5b-2391](../fragment-issues/row-5b-2391.md)). Ask for a tool that lets you pick, and click. Again, and leave the pick waiting past the time limit | The first gives the pick's own answer, and nothing says that Revit still waits for a click. The second still says to click or to press Esc. |
| | *Memory* | |
| **UE29** | **Ten different tools** ([row 5b-1110](../fragment-issues/section-5b-rows-1101-1125.md)). *Revit 2020 or 2024, and one of 2025 to 2027.* Read the line the add-in's log writes for each job (PC4 in [Group PC](group-pc.md)). Then two of the ten again | The memory added by each new tool is far below the 208 to 235 MB of before, and the two run again give the same answers. The log has no line that says Heron keeps compiled tools whole in memory. If it has one, write down the compiler it names: then the memory does not fall on that Revit. **Must refuse:** a tool that does not compile still says so. |
| **UE30** | **A tool with an optional view**: with the view given, then without | Both answers are right, and the second run's line says 0 compiled scripts added. |
| | *Tools, from the later requests* | |
| **UE31** | **The four fabrication tools** ([row 5b-2352](../fragment-issues/row-5b-2352.md)): Design to Fabrication, the PCF export, the connection check, and Change Fabrication Service Size version 2 - first another loaded service, then another size of the straights, arranged as in [Group MH](group-mh.md). *The oldest and the newest Revit there is, with a fabrication service loaded* | They run and answer as before; each part reads back on the new service, then at the new size. **Must refuse:** an ordinary pipe given to the PCF export; a service that is not loaded - nothing changes and the loaded ones are listed. |
| ~~**UE32**~~ | **The material of each form** (#2210). `REPORT_FAMILY_FORMS` in a family with four forms: a solid By Category, one with a named material, one linked to a material parameter, and a void. Then change the material of the current type | Each solid's line gives its material, and the third names the parameter it is linked to. After the change only that one is different. The void's line has no word about a material. |
| | *Which model an answer comes from, what UE19 to UE24 leave out* ([row 5b-2389](../fragment-issues/row-5b-2389.md)) | |
| **UE33** | **What goes by the view on the screen.** In the Companion, load the settings of the open view and colour the open view: with the chat's model in front, then with another one in front. Then Select by Category with that other one in front, and look at Heron's banner in Revit | With its own model in front both work. **Must refuse:** both, with another model in front, and nothing is coloured there. The banner says *Bring that model to the front first*, not that the model is not open. |
| **UE34** | **A copy of the project in front.** *Revit 2024 or later.* The chat works on a saved project; open a copy of its file too. Ask for sheets with both open and the copy in front, then with the first one closed. Then ask for a change | Both open: the sheets of the chat's own file. The first one closed: the copy answers, because a copy carries the same id; that was so before. **Must refuse:** the change, with *No open model saved at*. |
| **UE35** | **An older add-in with this chat.** *Before the new add-in is installed, or on a test PC with 0.5.0.* Two projects open: ask for sheets with the chat's model in front, then with the other one in front | The first answers. **Must refuse:** the second, as before; it is never shown as the chat's model. |
| | *On the Windows PC, nothing run in a model* | |
| **UE36** | **Two saved proving jobs** ([row 5b-2350](../fragment-issues/row-5b-2350.md)): `python tools/batch-prove.py <file> --dry-run` on `tools/jobs/create-wall-elevation-2026-10-14.yaml` and on `tools/jobs/snowdon-flow-direction.yaml`. A dry run only asks a connected Revit whether it is there | Each says `WOULD RUN`, with the live set-up step in the command it shows. If one is refused, write down its reason. **Must refuse:** nothing is run or changed in Revit. |
| | *Isolate, hide, reset and a move, in the model the chat works on* ([row 5b-2395](../fragment-issues/row-5b-2395.md)) | |
| **UE37** | **Isolate, hide and reset with another model in front.** Two projects made from one template, the chat on the first. Bring the second to the front and ask to isolate the walls, to hide the walls, and to reset. Then bring the first to the front and ask the three again | With the first in front all three work, in its view. **Must refuse:** with the second in front: *NOTHING was isolated* (*hidden*, *reset*), naming both and saying which to bring to the front. The view of the second is unchanged, its undo list has no new entry, and Heron switched no window. |
| **UE38** | **A move with another model in front.** The same two, something selected in the second and the second in front: ask to move the ducts 200 mm. Then the first in front, ask again, and say yes | With the first in front the preview counts and the yes moves them. **Must refuse:** with the second in front: *NOTHING was moved, and there is nothing to approve*, with no count. |
| **UE39** | **A yes after the window changed.** *Revit 2020 to 2023 for the first half.* Two new projects from one template, neither saved: preview a move in one, bring the other to the front, say yes. Again with two saved projects | **Must refuse:** nothing moves in either project, both times, and the answer names the project that was previewed. |
| **UE40** | **No model yet, and an old partner.** A new chat, two models open: isolate the walls as its first request. Then, *before the new add-in is installed, or on a test PC with 0.5.0*, the chat on one model and the other in front: isolate again | The first works in the model in front and names it. The second acts in the model in front, as before, and the answer says so: *before it could tell*. |
| | *A model never saved, and closing one of two* ([row 5b-2398](../fragment-issues/row-5b-2398.md), [row 5b-2399](../fragment-issues/row-5b-2399.md)) | |
| **UE43** | **A model never saved, closed, and another of its name open.** *Once on 2020 to 2023, once on 2024 or later, once with a family.* Save a scratch project as *Project1.rvt* and close it. Make a new project that Revit calls *Project1* and let the chat work on it; do not save it. Close it, open the saved one, and ask for a list, a selection and a small change | **Must refuse:** all three. The refusal says that the chat's model had no file and the open one has, or that it is another model. The saved project has no new undo entry. After *use this model* all three work. |
| **UE44** | **The first save in the middle of a chat.** A new project the chat works on: save it by hand under the same name Revit gave it, then ask for a list and a change. *Once on 2020 to 2023, once on 2024 or later, once with a family.* Then a new one that Heron itself saves | On 2024 and later the project goes on without a question; write down if it is refused, for then its id changed with the save. On 2020 to 2023 and for the family it is refused once, and *use this model* clears it. The one Heron saved goes on everywhere. |
| **UE45** | **Closing one of two of the same name.** Two copies of a scratch project in two folders, both open. Close the one behind, then look at Heron's banner and ask the chat which Revits are open. Then close the last one and ask again | The first time the one in front is still named. After the last one closes no model is named. |
| | *The Activity pane* ([row 5b-2397](../fragment-issues/row-5b-2397.md)) | |
| **UE42** | **Select and Zoom with two files of one name.** Two copies of a scratch project in two folders, both open. Change some elements from the chat in the first. Bring the second to the front and press Select, then Zoom, on that change. Then the first in front, and both again. Then close the first and press Select once more. Last, change something in a new project never saved, and press Select | With the first in front its elements are selected and zoomed to, and so are those in the new project. **Must refuse:** with the second in front *Nothing was selected*, with *Bring the other ... to the front*, and its selection is as it was; with the first closed, the pane names the file that is not open. No window is switched. |
| | *Select and Zoom take only what can be picked* ([row 5b-2401](../fragment-issues/row-5b-2401.md)) - an add-in built after pull request [#2317](https://github.com/Ajmalpshaik/Heron-AI/pull/2317) | |
| **UE46** | **Select on a new wall.** Make one wall from the chat, then press Select on that change in the Activity pane, and look at Properties | Only the wall is selected and Properties shows the wall, not *Multiple Categories Selected*. The pane says how many *cannot be picked by hand* and were left out. Write down what else was selected, if anything: sketch lines, the sun path, the work plane grid and viewports have a category, so they are not left out. |
| **UE47** | **Nothing that can be picked.** Select a door by hand. Then press Select on a change that made only a view template | **Must refuse:** *Nothing in this change can be selected*, and the door is still selected. If the change also holds something that can be picked, that is selected: take another change. |
| **UE48** | **In the Family Editor.** In a scratch family make one extrusion from the chat, then press Select on that change | The extrusion is selected, though it may have no category there. |
| **UE49** | **Zoom with no view that shows it.** Make a wall on Level 1. Leave only a plan of another level open, one that does not show the wall, and press Zoom. Then open a plan of Level 1 and press Zoom again | **Must refuse the first zoom:** *no open view seems to show it. Open a view of its level, then press Zoom again*, in one short text, and no view opens. The second zooms to the wall. |
| | *The report of family size tables* ([row 5b-2400](../fragment-issues/row-5b-2400.md)) - it needs no new add-in | |
| **UE50** | **`REPORT_FAMILY_TABLES_IN_PROJECT` with no name**, in a project with many loaded families, one of them open before the run. Then again with `nameContains` one of the names it did not look at | An answer comes before 50 seconds, with what it read and the names of the families it did not look at. No family it opened is left open; the one that was open stays open. The second run reads that family whole. |
| ~~**UE51**~~ | **The same with `timeLimitSeconds` 2** | **Must refuse** before any family is opened, naming 5 to 3600. |
| | *A refusal that hands back the old value* ([row 5b-2406](../fragment-issues/row-5b-2406.md), [D-255](../decisions/D-255.md)) - it needs no new add-in, only a chat started on a main with pull request [#2319](https://github.com/Ajmalpshaik/Heron-AI/pull/2319) | |
| ~~**UE52**~~ | **A formula Revit refuses.** In a scratch family with a parameter that already has a formula, set one that uses the parameter itself | **Must refuse:** the outcome line says REFUSED, not KEPT. The old formula and its value are still there in Family Types, and `heron_run_record` says REFUSED too. |
| ~~**UE53**~~ | **A formula that is good, then cleared.** The same parameter: set a good formula, then clear it | Both say KEPT, and Family Types shows each. If the clear says NOTHING CHANGED or REFUSED, write it down. |
| **UE54** | **Settings, the second value refused.** On a scratch project ask one of the energy, mechanical, structural or reinforcement settings tools for two values in one request, the second one Revit itself refuses | **Must refuse:** REFUSED, and the first setting reads its old value in Revit's own window. Write down the setting used; if Heron says no before Revit does, take another value. |
| | *A size table import that is refused* ([row 5b-2408](../fragment-issues/row-5b-2408.md)) - it needs no new add-in, only a chat started on a main with pull request [#2328](https://github.com/Ajmalpshaik/Heron-AI/pull/2328) | |
| ~~**UE55**~~ | **A size table Revit refuses, then one it takes.** In a scratch family with a size table, import a CSV named as the table, with one column heading Revit cannot read. Then the same with the heading put right. Then the bad one again in a scratch family with no table | **Must refuse** the first and the last: the outcome line says REFUSED, not KEPT and not NOTHING CHANGED, with Revit's reason. The table has the rows it had, and the last family has no table. The good one says KEPT. `heron_run_record` says the same three. |
| | *On a developer PC with no Revit open* | |
| **UE41** | **The test sweep's command line** ([row 5b-2396](../fragment-issues/row-5b-2396.md)): `python brain/heron_unit_test.py --help`, then `--suite test_ci_gates.py`, with the last letter of the option missing. Then `python tests/test_bridge_roundtrip.py`, and look in Heron's `bridges` folder before and after | The help is printed at once. **Must refuse:** the second, with exit 2. Nothing is run by either. After the round trip the folder holds the files it held before, and no new one. |

### UE35 on Revit 2024, 2026-12-27, before the new add-in

Run before the run below: the add-in built from main `f0afca3de`, the chat's code from `94aa66da2`, one scratch model in front.

| ID | Result | Left |
|---|---|---|
| UE35 | **Part, PASS.** Sheets answered with the chat's model in front, 22 of them. With the chat's pin changed by hand in the script to another id - not two real projects - sheets, views and levels were each refused, naming both models | two real projects, switched by a click |

### Run on Revit 2024, 2026-12-27

The add-in 0.5.0 built from main `9c8ab8b09`; two scratch copies of one small project and scratch families of one name, **not
workshared**; Changes, Admin and Publish on, both *Ask* switches off. Called through the Heron server's own functions from a
fresh process, not typed in a chat. Where a file had to be closed, Heron's own save-and-close did it; for the chat's own file
the script moved the chat's pin to the other one for that step and put it back. Nothing was closed by hand, and the banner, the
Companion and the Undo list were not looked at. For UE42 the owner pressed the buttons in Revit's Activity pane himself. A row not named here, but for UE35 above, has not run.

| ID | Result | Left |
|---|---|---|
| UE1 | **PASS.** *exactly* is REFUSED with the reason and nothing is scanned; *equals* with a value nothing has is ANSWERED, 0 found | - |
| UE10 | **Part, PASS.** Both refused in the tool's own words and nothing kept: 600 mm, its outcome line NOT ANSWERED; the run, named run 1, as needing at least two points | the banner; the gap report; one of 2025 to 2027 |
| UE14 | **Part, PASS**, ducts. Two alike unconnected: one extra and no *LOOK AT THESE EXTRAS FIRST*. With connected ends: it is said, and the end is named | pipes, flex, cable tray, conduit, fabrication parts; a tag, insulation |
| UE15 | **PASS.** The same point twice, and a second point 3000 mm above the first: *NOTHING WAS MIRRORED*, nothing changed. Two different points mirrored | - |
| UE16 | **Part, PASS.** A form, symbolic lines and a filled region with the last corner 0.5 mm off: one shape, and the 0.5 mm said. With the first corner itself nothing is said | detail lines; `CREATE_OPENING`; the profile that must be refused |
| UE17 | **Part, PASS.** Changed 0, the room is in `topBelowFloor`, and Revit counted no change to it | the room's limits read back afterwards |
| UE18 | **Part.** *attach all walls to the roof*: nothing was sent to Revit. The attach tool is not offered on 2024 | one wall selected; both on a release that has the tool |
| UE19 | **Not run as written** (it asks Revit 2020 to 2023). On 2024, with a copy of the same name in front: views said the chat's model is not the one in front; sheets and levels answered (the two files hold the same, so they do not show which answered); Select by Category refused, nothing selected | 2020 to 2023, two projects with different sheets, the other lists |
| UE20 | **PASS.** With another `Panel.rfa` in front, the chat's own answered: the forms report, the views and the parameter list each say it is not the one in front. With the chat's own closed, views, parameters, the forms report and a new form were each refused, *No open model saved at* | - |
| UE29 | **Part.** Two tools run again gave the same answers and added 0 compiled scripts, and no line says Heron keeps compiled tools whole. **What a new tool adds as its job ends is not far below:** 177 to 305 MB for each of the first seven. Revit gives it back: about 1.6 GB before the first, 2,874 MB after seven, 3,061 MB with 50 held. On 2026-12-26, with the older add-in, Revit held 13,183 MB with about 44 | 2020, or one of 2025 to 2027; that a tool that does not compile still says so |
| UE30 | **PASS.** Both answered, and the second run's line says 0 compiled scripts added | - |
| UE32 | **Part, PASS.** A solid reads By Category before it is given a material; then one reads the material it was given, one names the parameter it is linked to, and the void says nothing of a material | change the current type's material afterwards |
| UE33 | **Part, PASS.** Select by Category with the other model in front: refused, nothing selected | the Companion's load and colour; the banner |
| UE34 | **Part, PASS.** With the copy in front sheets answered; the two files hold the same sheets, so which file answered is not shown. With the first closed, the copy answered, and a duct run, a selection, an isolate and a move were each refused | sheets that differ between the two files |
| UE36 | **Part, PASS.** Both jobs said `WOULD RUN`; no fragment was run | the set-up step in the command it shows was not read |
| UE37 | **Part, PASS.** With the second in front each of the three was refused, nothing done, and said to bring the other forward; with the first in front all three worked | the second model's view and undo list |
| UE38 | **Part, PASS.** With the second in front: *NOTHING was moved, and there is nothing to approve*. With the first in front the preview counted and the yes moved them. The move was asked for the whole model | the same with something selected in the second |
| UE39 | **Part, PASS**, the second half: two saved projects, a preview in one, the other brought forward, then the yes: refused, naming the project that was previewed | the first half, on 2020 to 2023, two never saved |
| UE41 | **Part, PASS.** `--help` printed the help; the misspelled option printed it and ended with exit 2, nothing run | the bridge round trip and the `bridges` folder |
| UE42 | **Part, PASS**, the owner pressing. With the other file in front, **Select** on a change made in the first: *Nothing was selected*, with *Bring the other ... to the front*. With the first in front it selected the change's elements, one wall and one of no category; **Zoom** found no open view that shows them, said so in long words and changed nothing ([row 5b-2401](../fragment-issues/row-5b-2401.md)) | Zoom where the wall can be seen; Zoom with the other in front; the second's selection as it was; the first closed; a project never saved |
| UE45 | **Part, PASS.** The one behind closed; asked which Revits are open, the chat still named the one in front. That reply was not kept in the run's log: this is the note made while it ran | the banner; closing the last one |

### Run on Revit 2024, 2026-12-27, later the same day

Cards from main `dba1e2284`, on a new scratch model that was not saved as proof of anything; not workshared. Run by the session that had Revit open and
reported to the one that wrote this page, which had none. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UE2 | **Part, PASS.** 111 walls: 100 lines, *and 11 more*, and the record read from 200 on gives the rest | one that Revit refuses among them |
| UE50 | **Part, PASS**, the first half | the second run, with `nameContains` |
| UE51 | **PASS** | - |
| UE52 | **PASS** | - |
| UE53 | **PASS** | - |
| UE54 | **Not run as written.** Heron refused each bad second value before Revit was asked, and nothing was written. The structural settings took -5 | a second value that Revit itself refuses |
| UE55 | **PASS** | - |

Nothing here signs or promotes anything.

### Later run on Revit 2024, 2026-12-27 (third batch)

Main `7e257f02e` or `71e31e6d1`, a scratch project, by hand through Heron. No proof: nothing is signed or
promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UE18 | **Part, PASS**, the second half: *attach all walls to the roof* sent nothing and said *NOT ON REVIT 2024 ... declared for 2025, 2026, 2027*; *these walls* with nothing selected was REFUSED | the first half, one wall selected, on a release that has the tool |

### Later run on Revit 2024, 2026-12-27 (fourth batch)

A scratch project, by hand through Heron, each row on the commit it names. No proof: nothing is signed or
promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UE18 | **Part** (commit not named), the first half: one wall selected, *attach these walls to that roof* went to `SHAPE_WALL_TOPS_TO_ROOF`, REFUSED *there is no roof above it*; nothing changed | the attach itself, on a release that has the tool |

### Later run on Revit 2024, 2026-12-27 (seventh batch)

Main `bdbb635e2`, with one line that divides by zero added to a throwaway copy of a tool. Nothing is
signed or promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UE11 | **PASS.** *threw while running: Attempted to divide by zero*, NOT ANSWERED, and the crash count of the gap report went up by one | - |

### Later run on Revit 2024, 2026-12-28 (eighth batch)

Main `f8e4d65a5`, a scratch model made from one of Autodesk's samples. Nothing is
signed or promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UE54 | **FAIL.** Energy and mechanical settings, the second value refused by Revit: the first is put back and the words are right, but the outcome reads **KEPT** and must read REFUSED. Another session repairs it and records it | the outcome word, on the repair |

### Later run on Revit 2024, 2026-12-28 (ninth batch)

Cards as on main `f8e4d65a5`, scratch models made for the test. Nothing is
signed or promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UE14 | **Part, PASS.** Two alike ducts, cable trays and conduits: one extra each, no *LOOK AT THESE EXTRAS FIRST*; both ducts insulated: it names *Duct Insulations* | pipes (not named in this run), flex, fabrication parts, a tag |
| UE17 | **Part, PASS.** A room on Level 2 asked for an upper limit of Level 1 and 0: changed 0, in `topBelowFloor` | the room's limits read back |

### Later run on Revit 2024, 2026-12-28 (tenth batch)

Main `da5dcaaa2`, scratch models made for the tests. Nothing is signed or
promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UE16 | **FAIL** on `CREATE_OPENING` (version 7, a floor): a last corner 0.5 mm from the first, and a last corner equal to it, are both REFUSED as an edge with no length. The row asks for both to be taken ([row 5b-2546](../fragment-issues/row-5b-2546.md)). Nothing wrong was cut | `CREATE_OPENING` on the repair; detail lines; the profile that must be refused |

### Later run on Revit 2024, 2026-12-27 and 28 (eleventh batch)

Main `e45a55ae7`, scratch models and copies of Revit's own samples. Nothing is
signed or promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UE14 | **Part, PASS.** Pipes, flex pipes, conduits, cable trays and ducts: one extra each, no *LOOK AT THESE EXTRAS FIRST*; insulation and a tag on the extra are named, and a tag on one of two keeps that one | fabrication parts |
| UE32 | **PASS**, complete: *By Category*, *Glass*, *By Category (linked to Eve Mat)*, and the void's line says nothing of a material. After the type's material changed, only the linked one changed | - |
| UE50 | **Part, PASS.** On a copy of the HVAC sample with 96 families: 30.6 s, 80 read, 9 *NOT LOOKED AT* and named; `nameContains` then read one of them whole; no family left open | one of its families open before the run |

**After that run, 2026-12-28, by a session with no Revit:** `CREATE_OPENING` version 8 takes both corners UE16 asks for
([row 5b-2546](../fragment-issues/row-5b-2546.md)). Not tested in Revit; UE16 stays FAIL until VF4 and VF5 of [Group VF](group-vf.md) have run.

### Run on Revit 2024, 2026-12-28, the night run

Main `a633f7717`, scratch models and Revit's own samples. Nothing is signed or
promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UE3 | **Part, PASS**: in the load report's questions the number is there once. Beside it, with FIX9: `revit_building_loads` asks about a space numbered *P1* as *P*; repaired since in code, not run in Revit ([row 5b-2591](../fragment-issues/row-5b-2591.md)) | the load report, its 3D view and its Companion page |

### Run on Revit 2024, 2026-12-28, thirteenth batch

Scratch models and copies of Revit's own samples. Each row names its commit. Nothing is signed
or promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UE40 | **Part, PASS**, the first half (main `869639d19`, two models open, a new chat): *isolate the ducts* as its first request works in the model in front and names it; while another chat held the model it was refused with the wait named | the old partner: the chat on one model and the other in front, on an older add-in |

### Run on Revit 2024, 2026-12-28, fourteenth batch

Scratch models and copies of Revit's own samples. Each row names its commit. Nothing is signed
or promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UE2 | **PASS**, complete (main `60ce409fc`): 112 lines and *Project Information* in one delete: 112 deleted, 100 lines and *and 12 more* with the record to read, the refused one in full in Revit's words; the record pages with `offset=` | - |
| UE14 | **Part, PASS** (commit not named): cable trays, conduits, pipes, ducts and flex ducts, two alike: 1 extra each and no *LOOK AT THESE EXTRAS FIRST*; with one pipe insulated the insulated one is kept; of a tagged duct and a bare one the tagged is kept | fabrication parts |
| UE16 | **FAIL** on a floor, PASS on a wall (commit not named): `CREATE_OPENING` refused an outline whose last corner is the first, or 0.5 mm from it, *Two boundary points are in the same place*, in a floor ([row 5b-2546](../fragment-issues/row-5b-2546.md)); in a wall the same closed outline was taken and a 1000 x 1000 opening KEPT | `CREATE_OPENING` in a floor on the repair; the detail lines; the profile that must be refused |
| UE17 | **Part, PASS** (commit not named): a room on Level 1 asked for that level and 0: 0 set, *would have had a top at or below their own floor and were left alone*; with 2500, KEPT, the top at 2500 | the limits of the refused room read back |
| UE50 | **Part, PASS** (commit not named): with no name, 31 s, 57 of 383 families read, 9 tables, the 318 not looked at named; with `nameContains`, 6 read and 6 tables in 3.7 s; none left open | one of the families open before the run |

### Run on Revit 2024, 2026-12-28, fifteenth batch

Scratch models and copies of Revit's own samples. Each row names its commit. Nothing is signed
or promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UE17 | **PASS**, complete (main `f1b95dd09`): asked for its own level and 0: 0 set, *would have had a top at or below their own floor and were left alone*, and Upper Limit L1 and Limit Offset 2500 read back as before | - |
