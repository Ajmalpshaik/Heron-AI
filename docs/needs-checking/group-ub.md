# Needs checking — Group UB

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group UB - a dry run that deletes views, types or families leaves them in the model (D-252) - PARTLY RUN ON REVIT 2024 (2026-12-26 and 2026-12-27)

**Tracked as GitHub issue [#2201](https://github.com/Ajmalpshaik/Heron-AI/issues/2201) since 2026-12-26** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

A delete that a Revit box stops is issue [#2202](https://github.com/Ajmalpshaik/Heron-AI/issues/2202): the same cause.

**Why:** [row 5b-2354](../fragment-issues/row-5b-2354.md): a dry run said *rolled back* with 106 elements gone.

**What has been checked, and where:** without Revit only - the rule in `tests/Heron.RollbackWitness.TestHost`, the
order of the run in `tests/test_rollback_witness.py` and `tests/test_delete_box.py`, and the add-in built for
Revit 2020 to 2027. **What ran in Revit since is in the results below.** The cause was read from Revit's journals, not reproduced on purpose.

**Where:** Ajmal PS's PC, Revit 2024, with this add-in installed. **A new scratch model made for this, saved, with
worksharing on - never a project model, not even a copy of one.** In it: 3 floor plans, a section, a schedule, a
sheet and 2 view templates in use, 2 loaded families with several types, 5 ducts. Keep the model's element count from
before each step. After each step search the newest journal for `FLUSH-ed`.

| ID | Do this | Pass looks like |
|---|---|---|
| **UB1** | **An ordinary dry run still holds.** Dry run `delete-elements` on the 5 ducts | Rolled back, *all N elements that were in the model before are still there*; the ducts are there; no `FLUSH-ed` line |
| **UB2** | **The fault.** Dry run `delete-elements` on a floor plan, the section, the schedule, the sheet and a view template | Rolled back, and it says it was taken back before it was finished; the count it would delete is given; all of them open and the views still use the template; the element count is the same; **no `FLUSH-ed` line** |
| **UB3** | **Types and families.** Dry run a purge, then a dry run `delete-elements` on one loaded family | As UB2, for types and families |
| **UB4** | **The Delete box.** *Ask to Delete* on. Send the UB2 delete to keep; press *Do not delete*. Send it again and press *Delete* | First: nothing gone, no `FLUSH-ed` line. Second: exactly what the box listed is gone, kept, and neither the box nor the reply promises Ctrl+Z. **If the reply says *DELETED AND NOT SHOWN IN THE BOX*,** Revit deleted more while it finished: write down how many, and look for each id in the model |
| **UB5** | ***Ask to Keep* on, *Ask to Delete* off.** Send the UB2 delete to keep | The Delete box comes, not Keep or Discard; *Do not delete* leaves all of it |
| **UB6** | **No false alarm.** A dry run each of a move, a created wall, a renamed type and a delete of a wall with doors | Each says the rollback held |
| **UB7** | **A model that is not workshared.** UB2 again in a plain new project | As UB2 |
| **UB8** | **Time and memory.** UB1 on the largest sample model at hand, with the installed add-in and with this one. Read Revit's memory in Task Manager before the run, its highest during it, and after it | Write down both times, the memory each time and the model's element count. The memory comes back down after the run |
| **UB9** | **A title block edit is not a view delete.** Add a sheet whose title block shows a revision schedule, with one revision on the sheet. Write a text to a title block parameter with `write-element-parameters`: as a dry run; kept with both *Ask* switches off; kept with *Ask to Delete* on. Then the control: a dry run that deletes the sheet | Dry run: rolled back, the old text and the revision schedule are there, no `FLUSH-ed` line. **Write down whether the reply says it deletes a view, a type or a family**; if it does, an ordinary title block edit is being treated as a view delete, and that goes in [row 5b-2354](../fragment-issues/row-5b-2354.md) with the numbers it gave. Kept: the new text is there and so is the revision schedule. With *Ask to Delete* on: write down whether the Delete box comes and what it lists. The control must say it deletes a view |
| **UB10** | **A view made by an earlier step.** In one request, a step that makes a floor plan and then `delete-elements` on it: as a dry run, and kept with *Ask to Delete* on | Dry run: rolled back, no floor plan left behind, no `FLUSH-ed` line. Kept: refused, and it says to send the earlier steps first; no floor plan left behind |
| **UB11** | **A change Revit will not accept.** Dry run a change that Revit refuses with an error in the plain interface too, then send the same to keep with both *Ask* switches off | Both: refused, the reply gives a reason a modeller can act on, nothing changed, no `FLUSH-ed` line. Write down both replies: the dry run may give less of Revit's own words than the keep |

### Run on Revit 2024, 2026-12-26

A scratch project from Revit's own systems template, **not workshared**, so nothing here answers for a workshared model.
Changes, Admin and Publish on, both *Ask* switches off, the add-in built from main `f0afca3de`. The newest journal held no
`FLUSH-ed` line at any time; older journals on the same PC do hold the word, so the search finds it.

| ID | Result | Left |
|---|---|---|
| UB1 | **PASS.** With `expectedCount` 5 it stopped and named 15; with 15 it deleted 15 and rolled back. 3,996 elements before and after, every id still there | the workshared model |
| UB2 | not run: no workshared model at hand | all of it |
| UB3 | **PASS.** 328 unused families: 659 elements would go, one refused in Revit's own words, rolled back, all there | the workshared model |
| UB6 | **PASS.** A created wall, a changed wall type, a renamed type, a written sheet value, a moved duct and a wall with a door (it named the door that goes too): each said the rollback held | the workshared model |
| UB7 | **PASS.** A section, a schedule, a ceiling plan and two templates in use: 29 would go, *took it back before finishing it*, all there, the views still follow their templates. A sheet alone: 15 would go, the same | - |
| UB9 | **Part.** One text written on 22 sheets, as a dry run and kept with both *Ask* switches off: an ordinary change, not a view delete | a title block with a revision schedule; *Ask to Delete* on; the control |
| UB11 | **PASS.** A mirror of joined walls that Revit refused, as a dry run and sent to keep with both *Ask* switches off: the same reply both times, with Revit's words, *Element is reversed*, and the wall; all there | the workshared model |

UB4, UB5, UB8 and UB10 were not run. **UB4 and UB5 need a person at the box.**

### Run on Revit 2024, 2026-12-27

A scratch copy of one small project, **not workshared**; Changes on, *Ask to Delete* on, *Ask to Keep* off, the add-in 0.5.0
built from main `9c8ab8b09`. The delete was sent through the Heron server's own functions, and the owner pressed the box's
buttons himself.

| ID | Result | Left |
|---|---|---|
| UB4 | **Part, PASS**, on a wall and a floor plan view, not the UB2 delete. *Do not delete*: nothing gone, both read again. *Delete*: both gone with what went with them, and kept; the box said Ctrl+Z may not put them back, and the reply says Heron cannot take it back itself. The box showed 13 elements and the reply counts 14 deleted: the fourteenth is an id that was not in the model before, which the reply says Heron cannot name ([row 5b-2354](../fragment-issues/row-5b-2354.md)). No `FLUSH-ed` line either time | the UB2 delete, with its sheet, schedule, section and templates; a workshared model |

### Run on Revit 2024, 2026-12-27, later the same day

Cards from main `dba1e2284`, on a new scratch model that was not saved as proof of anything; not workshared. Run by the session that had Revit open and
reported to the one that wrote this page, which had none. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UB6 | **PASS** for a move, a created wall and a delete: each rolled back and said so | the renamed type in this run; the workshared model |

Nothing here signs or promotes anything.
