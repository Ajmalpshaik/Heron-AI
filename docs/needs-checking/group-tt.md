# Needs checking — Group TT

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-12-22 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group TT - safety first: Heron's own buttons, boxes, undo words and reads in Revit, changed in the overnight check - BUILT, NOT RUN IN REVIT (2026-12-22)

**Tracked as GitHub issue [#2127](https://github.com/Ajmalpshaik/Heron-AI/issues/2127) since 2026-12-22** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** mistakes found by reading Heron's own Revit side on 2026-12-21 and 2026-12-22 and put right: a change told as written after a Discard, an undo offered when nothing moved, a grant that could outlive its keep, and reads that left something out. The six reads whose signed proof this made stale are on [row 5b-2345](../fragment-issues/row-5b-2345.md).

**What has been checked, and where:** without Revit only, in cloud sessions: every changed tool compiles for each Revit release it claims, and the test suites that name it ran. **Never run in a Revit, and nothing here is a proof.**

**Where:** Ajmal PS's PC, on a scratch copy or a sample model - never a working model. Revit 2024 unless a row names another release. Ask to Keep ON where a row says so.

| ID | Do this | Pass looks like |
|---|---|---|
| **TT1** | **The new add-in is in.** Build, reinstall, start Revit, open Heron > AI Bridge > Settings | Heron's tab and its buttons are there, Settings opens and its switches work, and `revit_health` answers. **Negative:** no switch for *Save before unproven tools* and no empty button |
| **TT2** | **A Discard is told as a Discard.** Ask to Keep ON. Press **Discard** once on each: Finalize on the loads page, Place on the Sprinkler Layout, Apply on the element table | Each says nothing was written or placed, and the loads page's step 4 has no tick. **Then Keep once:** it says it was written |
| **TT3** | **A normal change still reads as kept.** Ask to Keep OFF, move one duct from the chat; then take it back with Revit's own Undo | The reply says it was kept, as one step in Revit's undo list; one Undo puts it back |
| **TT4** | **Nothing moved, so no undo is offered.** Pin two ducts and ask Heron to move them | It says nothing moved, and not to press Ctrl+Z for it. Look at Revit's undo list: the last entry is still your own work |
| **TT5** | **The Keep box's words.** Try a DRAFT tool once (`try-once`) | The box reads *"'...' is being tried once. Keep what it did?"*, and never *has never been proved*. **Negative:** Discard leaves the model as it was |
| **TT6** | **Keep the rest of this chat ends by itself.** Ask to Keep ON, press the box's third link, make one more change, then wait ten minutes and make another | The second change is kept without the box; after ten quiet minutes the box comes back |
| **TT7** | **Save As does not look like another model.** On a new project, ask Heron to save it under a name, then make any change ([row 5b-2327](../fragment-issues/row-5b-2327.md)) | No *another model is in front* sentence. **Negative:** really switch to another open project - the sentence must come |
| **TT8** | **Stop the chat's connection during a Finalize** (Disconnect on the ribbon while it runs) | It does not say *nothing was written*; it says Heron cannot tell, and where to look |
| **TT9** | **Isolate and hide doors.** On a plan with doors: *isolate the doors*, *hide the doors*, then *reset* | Only doors show, then no doors, then all as before. **Negative:** *isolate the dooors* is refused and the view does not change |
| **TT10** | **Read door parameters.** Ask for the parameters of the doors | Doors are read (they were refused before). **Negative:** a made-up category is refused by name |
| **TT11** | **A two-line note.** Set a text note's text to two lines from the chat | Both lines are in the note. **Negative:** a values line Heron cannot read is refused and named, and the note stays as it was |
| **TT12** | **The model reads.** Ask for levels, views, schedules, sheets, links, rooms | A level holding only ducts is not called empty; sheets are not counted as views; the schedule count equals the Project Browser's; one titleblock family in two sizes is ONE family; a loaded cloud link reads loaded and an unloaded one unloaded; a room not enclosed, two rooms in one space and an area not enclosed are each under their own name |
| **TT13** | **The connection.** Disconnect and connect five times with `revit_health` after each; run `python mcp/client/heron_bridge_client.py fragment report-level-elevations` (it named the retired `list-levels` until 2026-12-27, [row 5b-2403](../fragment-issues/row-5b-2403.md)), then ask the chat to read at once | Every one answers; the chat is not refused because the command still holds Revit |
| **TT14** | **Choosing by number.** Two Revits open, ask for the list, open a third Revit, then answer *2* | It works on the Revit that was number 2 in the list you saw. **Negative:** close that Revit first - nothing is chosen and a new list is shown |
| **TT15** | **The windows' words.** Open Bridge Status, Commands and Activity | The text fits and is not cut; neither window promises a Keep question that is off; an Activity row from an earlier day shows its date |

Nothing here signs or promotes anything.
