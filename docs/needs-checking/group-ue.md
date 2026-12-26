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
[#2284](https://github.com/Ajmalpshaik/Heron-AI/pull/2284) and [#2285](https://github.com/Ajmalpshaik/Heron-AI/pull/2285) were merged after
[Group UC](group-uc.md) was written.

**What has been checked, and where:** without Revit only. The code compiles, the suites named in the rows run its rules, and the
windows were drawn on Windows outside Revit. **Nothing here has run in Revit, and nothing here is a proof.**

**Where:** the owner's PC with this add-in installed, **a new scratch model or a copy of a sample, never a real job model**. Revit 2024
first. UE10 to UE13 also on one of 2025 to 2027, where that release is there. UE7 needs a test PC whose policy holds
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
| **UE10** | **Find Duplicates with a tolerance of 600 mm** | *refused: ...* in the tool's own words, the banner *The tool refused - see the chat*, nothing kept, and the gap report counts it as declined, not as a crash. |
| **UE11** | **A real crash.** A small tool of your own that divides by zero | **Must not change:** it still says *threw while running*, and the gap report counts it. |
| **UE12** | **A tool that presses a button.** A small tool that looks up Revit's `ID_VIEW_ZOOM_FIT` and posts it; then the same with the id of the Heron button | First: it runs. **Must refuse:** the second is refused before anything is pressed, and nothing connects. |
| **UE13** | **Heron's own Undo**, and `open-render-dialog` | Both work as before. |
| | *Tools* | |
| **UE14** | **Find Duplicates, two alike pipes** on one line, nothing connected and no tag. The same with ducts and with flex. Then give the extra one a tag, insulation or a connected end | One extra, and no *LOOK AT THESE EXTRAS FIRST*. **Must still speak:** the tag, the insulation or the connected end is named. |
| **UE15** | **Mirror with the same point twice**; then with the second point 3000 mm straight above the first; then with two different points | The first two: *NOTHING WAS MIRRORED*, and nothing changed. The third mirrors as before. |
| **UE16** | **A last corner that is nearly the first.** `CREATE_FAMILY_FORMS`: `kind=extrusion workPlane=Ref. Level profile=0,0; 100,0; 100,50; 0,50; 0.5,0 startMm=0 endMm=10 solid=true`; then with the last corner 0,0. The same two shapes with `DRAW_FAMILY_FILLED_REGION` | One form, and *0.5 mm from the first corner*. With 0,0 nothing is said of it. **Must refuse:** `profile=0,0; 100,0; 0.5,0`, in both tools. |
| **UE17** | **`SET_ROOM_LIMITS`.** A room on Level 2, asked for an upper limit of Level 1 and offset 0 | Changed 0, the room is in `topBelowFloor`, and its values are as they were. |
| **UE18** | **Words that name more than is selected.** With one wall selected, type *attach these walls to that roof*; then *attach all walls to the roof* | First: only that wall. **Must refuse:** the second starts nothing by itself. |

Nothing here signs or promotes anything.
