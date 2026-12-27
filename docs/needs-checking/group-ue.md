# Needs checking — Group UE

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-12-26 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group UE - what the last repairs of 2026-12-26 changed in Heron's replies, windows and tools - BUILT, NOT RUN IN REVIT (2026-12-26)

**Tracked as GitHub issue [#2291](https://github.com/Ajmalpshaik/Heron-AI/issues/2291) since 2026-12-26** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** pull requests [#2270](https://github.com/Ajmalpshaik/Heron-AI/pull/2270), [#2281](https://github.com/Ajmalpshaik/Heron-AI/pull/2281),
[#2284](https://github.com/Ajmalpshaik/Heron-AI/pull/2284), [#2285](https://github.com/Ajmalpshaik/Heron-AI/pull/2285), [#2286](https://github.com/Ajmalpshaik/Heron-AI/pull/2286),
[#2293](https://github.com/Ajmalpshaik/Heron-AI/pull/2293), [#2294](https://github.com/Ajmalpshaik/Heron-AI/pull/2294),
[#2296](https://github.com/Ajmalpshaik/Heron-AI/pull/2296), [#2299](https://github.com/Ajmalpshaik/Heron-AI/pull/2299), [#2301](https://github.com/Ajmalpshaik/Heron-AI/pull/2301) and
[#2302](https://github.com/Ajmalpshaik/Heron-AI/pull/2302) were merged after [Group UC](group-uc.md) was written. What they changed in a check that
is already in Group UC is in that row: UC7, UC8, UC28, UC30, UC37, UC41 and UC76.

**What has been checked, and where:** without Revit only. The code compiles, the suites named in the rows run its rules, and the
windows were drawn on Windows outside Revit. **Nothing here has run in Revit, and nothing here is a proof.**

**Where:** the owner's PC with this add-in installed, **a new scratch model or a copy of a sample, never a real job model**. Revit 2024
first. UE19 to UE24 name the release they need, and the test files are made for them. UE10 to UE13 also on one of 2025 to 2027, where that release is there. UE7 needs a test PC whose policy holds
Changes off. [Group UB](group-ub.md) comes before any delete.

| ID | Do this | Pass looks like |
|---|---|---|
| | *What Heron says in the chat* | |
| **UE1** | **A search that refuses.** `revit_read` `SELECT_BY_PARAMETER_VALUE` with `matchMode=exactly`; then with `matchMode=equals` and a value nothing has | First: REFUSED, with the reason. Second: ANSWERED, 0 found - a search that ran and found nothing is no refusal. |
| **UE2** | **A big delete.** On a scratch model delete more than 100 elements in one go, one of which Revit refuses. Then `heron_run_record` on that run | 100 lines, then *and N more* and where they are. The record lists every one. The refused one is in the reply in full. |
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
| **UE11** | **A real crash.** A small tool of your own that divides by zero | **Must not change:** it still says *threw while running*, and the gap report counts it. |
| **UE12** | **A tool that presses a button.** A small tool that looks up Revit's `ID_VIEW_ZOOM_FIT` and posts it; then the same with the id of the Heron button | First: it runs. **Must refuse:** the second is refused before anything is pressed, and nothing connects. |
| **UE13** | **Heron's own Undo**, and `open-render-dialog` | Both work as before. |
| | *Tools* | |
| **UE14** | **Find Duplicates, two alike pipes** on one line, nothing connected and no tag. The same with ducts, flex, cable tray, conduit and fabrication parts. Then give the extra one a tag, insulation or a connected end | One extra, and no *LOOK AT THESE EXTRAS FIRST*. **Must still speak:** the tag, the insulation or the connected end is named. |
| **UE15** | **Mirror with the same point twice**; then with the second point 3000 mm straight above the first; then with two different points | The first two: *NOTHING WAS MIRRORED*, and nothing changed. The third mirrors as before. |
| **UE16** | **A last corner that is nearly the first.** `CREATE_FAMILY_FORMS`: `kind=extrusion workPlane=Ref. Level profile=0,0; 100,0; 100,50; 0,50; 0.5,0 startMm=0 endMm=10 solid=true`; then with the last corner 0,0. The same two shapes with `DRAW_FAMILY_FILLED_REGION`, `DRAW_FAMILY_DETAIL_LINES` and `DRAW_FAMILY_SYMBOLIC_LINES`, and with `CREATE_OPENING` in a project | One form, and *0.5 mm from the first corner*. With 0,0 nothing is said of it. **Must refuse:** `profile=0,0; 100,0; 0.5,0`, in the first two tools. |
| **UE17** | **`SET_ROOM_LIMITS`.** A room on Level 2, asked for an upper limit of Level 1 and offset 0 | Changed 0, the room is in `topBelowFloor`, and its values are as they were. |
| **UE18** | **Words that name more than is selected.** With one wall selected, type *attach these walls to that roof*; then *attach all walls to the roof* | First: only that wall. **Must refuse:** the second starts nothing by itself. |
| | *Which model an answer comes from* | |
| **UE19** | **Two open projects of one name** ([row 5b-2377](../fragment-issues/row-5b-2377.md)). *Revit 2020 to 2023.* `Tower.rvt` in folder A and `Tower.rvt` in folder B, with different sheets. In a chat that works on A, ask for sheets, views, levels, rooms, schedules, systems, parameters, families, groups, links, worksets, phases, annotation, CAD imports and the export check, first with A in front, then with B in front. Then Select by Category, the same two ways | A in front: every answer is A's. **Must refuse:** B in front, each answer is refused and says that the model in front is a different one with the same name. Select by Category is refused too; write down whether B's own selection had already changed, which is [row 5b-2389](../fragment-issues/row-5b-2389.md). |
| **UE20** | **Two families of one name.** *Any release.* `Panel.rfa` from two folders, both open: parameters and views | The one the chat works on answers. **Must refuse:** the other one, when it is in front. |
| **UE21** | **A model without a file, and a detached one.** *Revit 2020.* Two list reads on each. Save the first one under the same name and read again | Every read answers. **Must refuse:** a model of another name in front. |
| **UE22** | **A cloud model, and a central model with a local copy.** *One of 2020 to 2023, and 2024.* Read, synchronise by hand, read again | Both reads answer. Write down the path Heron gives. **Must refuse:** another model in front. |
| **UE23** | **A Save As by hand in the middle of a chat, and a path in other capitals.** *Revit 2020:* save under the same name in another folder, then read; and open the file again through a path typed in other capitals, then read. *Revit 2024:* a new chat that has only read lists; save under a new name, read, then ask for a change | Other capitals: it answers. 2024: the read answers. **Must refuse:** 2020, the read after Save As; 2024, the change, with *No open model saved at* and nothing changed. In both, *use this model* clears it. |
| **UE24** | **A saved file and a model never saved, of one title** ([row 5b-2390](../fragment-issues/row-5b-2390.md)). *One of 2020 to 2023, and once with a family.* The chat works on the saved file; bring the other one to the front and read | **Must refuse:** the read, with the offer to say *use this model*. Must pass: a chat that works on a model never saved carries on after that model is saved under the same name. |
| | *What Heron says while Revit works* | |
| **UE25** | **A slow delete** ([row 5b-2376](../fragment-issues/row-5b-2376.md)). Ask to Delete on, a short waiting time, and a delete that takes Revit longer than that. Press Delete in time. Again, and leave the box open past the wait, then press Delete | First: *You pressed Delete in Revit*, and it is *NOT KNOWN YET* whether they are deleted, with the run's id; `heron_run_record` says later how it ended. **Must refuse:** the box left open: *NOTHING IS DELETED*, and nothing is, whatever is pressed after. |
| **UE26** | **The same with Close without saving and with Keep** | The same words, for that button. **Must not:** a Discard or Esc is never told as a yes. |
| **UE27** | **A second change while the first is busy** ([row 5b-2392](../fragment-issues/row-5b-2392.md)). Press Delete on a slow delete and send another change at once. Again, with the box still open | First: *still carrying out your last answer (Delete)*. With the box open: *Answer that box first*. **Must refuse:** the second change is not sent, in both. |
| **UE28** | **A click in Revit** ([row 5b-2391](../fragment-issues/row-5b-2391.md)). Ask for a tool that lets you pick, and click. Again, and leave the pick waiting past the time limit | The first gives the pick's own answer, and nothing says that Revit still waits for a click. The second still says to click or to press Esc. |
| | *Memory* | |
| **UE29** | **Ten different tools** ([row 5b-1110](../fragment-issues/section-5b-rows-1101-1125.md)). *Revit 2020 or 2024, and one of 2025 to 2027.* Read the line the add-in's log writes for each job (PC4 in [Group PC](group-pc.md)). Then two of the ten again | The memory added by each new tool is far below the 208 to 235 MB of before, and the two run again give the same answers. The log has no line that says Heron keeps compiled tools whole in memory. If it has one, write down the compiler it names: then the memory does not fall on that Revit. **Must refuse:** a tool that does not compile still says so. |
| **UE30** | **A tool with an optional view**: with the view given, then without | Both answers are right, and the second run's line says 0 compiled scripts added. |
| | *Tools, from the later requests* | |
| **UE31** | **The four fabrication tools** ([row 5b-2352](../fragment-issues/row-5b-2352.md)): Design to Fabrication, the PCF export, the connection check, and Change Fabrication Service Size version 2 - first another loaded service, then another size of the straights, on the model of [Group MH](group-mh.md). *The oldest and the newest Revit there is, with a fabrication service loaded* | They run and answer as before; each part reads back on the new service, then at the new size. **Must refuse:** an ordinary pipe given to the PCF export; a service that is not loaded - nothing changes and the loaded ones are listed. |
| **UE32** | **The material of each form** (#2210). `REPORT_FAMILY_FORMS` in a family with four forms: a solid By Category, one with a named material, one linked to a material parameter, and a void. Then change the material of the current type | Each solid's line gives its material, and the third names the parameter it is linked to. After the change only that one is different. The void's line has no word about a material. |
| | *Which model an answer comes from, what UE19 to UE24 leave out* ([row 5b-2389](../fragment-issues/row-5b-2389.md)) | |
| **UE33** | **What goes by the view on the screen.** In the Companion, load the settings of the open view and colour the open view: with the chat's model in front, then with another one in front. Then Select by Category with that other one in front, and look at Heron's banner in Revit | With its own model in front both work. **Must refuse:** both, with another model in front, and nothing is coloured there. The banner says *Bring that model to the front first*, not that the model is not open. |
| **UE34** | **A copy of the project in front.** *Revit 2024 or later.* The chat works on a saved project; open a copy of its file too. Ask for sheets with both open and the copy in front, then with the first one closed. Then ask for a change | Both open: the sheets of the chat's own file. The first one closed: the copy answers, because a copy carries the same id; that was so before. **Must refuse:** the change, with *No open model saved at*. |
| **UE35** | **An older add-in with this chat.** *Before the new add-in is installed, or on a test PC with 0.5.0.* Two projects open: ask for sheets with the chat's model in front, then with the other one in front | The first answers. **Must refuse:** the second, as before; it is never shown as the chat's model. |
| | *On the Windows PC, nothing run in a model* | |
| **UE36** | **Two saved proving jobs** ([row 5b-2350](../fragment-issues/row-5b-2350.md)): `python tools/batch-prove.py <file> --dry-run` on `tools/jobs/create-wall-elevation-2026-10-14.yaml` and on `tools/jobs/snowdon-flow-direction.yaml`. A dry run only asks a connected Revit whether it is there | Each says `WOULD RUN`, with the live set-up step in the command it shows. If one is refused, write down its reason. **Must refuse:** nothing is run or changed in Revit. |

Nothing here signs or promotes anything.
