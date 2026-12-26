# Needs checking — Group UB

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group UB - a dry run that deletes views, types or families leaves them in the model (D-252) - BUILT, NOT RUN IN REVIT (2026-12-23)

**Tracked as GitHub issue [#2201](https://github.com/Ajmalpshaik/Heron-AI/issues/2201) since 2026-12-26** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

A delete that a Revit box stops is issue [#2202](https://github.com/Ajmalpshaik/Heron-AI/issues/2202): the same cause.

**Why:** [row 5b-2354](../fragment-issues/row-5b-2354.md): a dry run said *rolled back* with 106 elements gone.

**What has been checked, and where:** without Revit only - the rule in `tests/Heron.RollbackWitness.TestHost`, the
order of the run in `tests/test_rollback_witness.py` and `tests/test_delete_box.py`, and the add-in built for
Revit 2020 to 2027. **Never run in a Revit.** The cause was read from Revit's journals, not reproduced on purpose.

**Where:** Ajmal PS's PC, Revit 2024, with this add-in installed. **A new scratch model made for this, saved, with
worksharing on - never a project model, not even a copy of one.** In it: 3 floor plans, a section, a schedule, a
sheet and 2 view templates in use, 2 loaded families with several types, 5 ducts. Keep the model's element count from
before each step. After each step search the newest journal for `FLUSH-ed`.

| ID | Do this | Pass looks like |
|---|---|---|
| **UB1** | **An ordinary dry run still holds.** Dry run `delete-elements` on the 5 ducts | Rolled back, *all N elements that were in the model before are still there*; the ducts are there; no `FLUSH-ed` line |
| **UB2** | **The fault.** Dry run `delete-elements` on a floor plan, the section, the schedule, the sheet and a view template | Rolled back, and it says it was taken back before it was finished; the count it would delete is given; all of them open and the views still use the template; the element count is the same; **no `FLUSH-ed` line** |
| **UB3** | **Types and families.** Dry run a purge, then a dry run `delete-elements` on one loaded family | As UB2, for types and families |
| **UB4** | **The Delete box.** *Ask to Delete* on. Send the UB2 delete to keep; press *Do not delete*. Send it again and press *Delete* | First: nothing gone, no `FLUSH-ed` line. Second: exactly what the box listed is gone, kept, and neither the box nor the reply promises Ctrl+Z, and the reply does not say *Revit then counted* another number |
| **UB5** | ***Ask to Keep* on, *Ask to Delete* off.** Send the UB2 delete to keep | The Delete box comes, not Keep or Discard; *Do not delete* leaves all of it |
| **UB6** | **No false alarm.** A dry run each of a move, a created wall, a renamed type and a delete of a wall with doors | Each says the rollback held |
| **UB7** | **A model that is not workshared.** UB2 again in a plain new project | As UB2 |
| **UB8** | **Time.** UB1 on the largest sample model at hand, with the installed add-in and with this one | Write down both times |

Nothing here signs or promotes anything.
