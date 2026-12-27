# Needs checking — Group TZ

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-12-22 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group TZ - nine new tools and Navisworks links - PARTLY RUN ON REVIT 2024 (2026-12-27)

**Tracked as GitHub issue [#2133](https://github.com/Ajmalpshaik/Heron-AI/issues/2133) since 2026-12-22** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** tools a modeller asks for that Heron did not have, built at DRAFT on 2026-12-21 and 2026-12-22. Each has a job file in `tools/jobs/` named for it, dated 2026-12-21 or 2026-12-22, and a test plan beside the tool.

**What has been checked, and where:** without Revit only, in cloud sessions: every changed tool compiles for each Revit release it claims, and the test suites that name it ran. **What ran in Revit since is in the results below, and nothing here is a proof.**

**Where:** Ajmal PS's PC, on a scratch copy or a sample model - never a working model. Revit 2024 unless a row names another release. Changes ON, and Publish ON for the three exports.

**First:** merge, build and reinstall the add-in, close Revit and open it again (row 1 of [Group TT](group-tt.md)).

| ID | Do this | Pass looks like |
|---|---|---|
| **TZ1** | `SET_LINK_DISPLAY` (2024 or later): a link By Linked View in one plan, then back By Host View | The Visibility/Graphics dialog shows each. **Negative:** a view whose template holds the links is refused by name |
| **TZ2** | `EDIT_PANEL_SCHEDULE`: a spare on an empty slot, then move a circuit to another slot | The panel schedule shows both. **Negative:** a slot in use is refused and stays as it was |
| **TZ3** | `SET_SHEET_COLLECTION` (2025 or later): two sheets into a new collection *Tender*, then out with *none* | The Project Browser shows it. **Negative:** a sheet number that is not there is named; on 2024 it is refused in words |
| ~~**TZ4**~~ | `EDIT_ASSEMBLY_MEMBERS`: add one pipe to an assembly, take one out | The assembly holds what was asked. **Negative:** taking every member out is refused |
| **TZ5** | `REPORT_COPY_MONITORED`: a model that copy-monitors two levels of a link and has one level of its own | The two are listed under their link and the one as not monitored, and it says Revit does not name the element watched. **Negative:** no link - says none |
| **TZ6** | `CHECK_FABRICATION_CONNECTIONS` (needs a fabrication configuration): two straights joined well, two 5 mm apart | The gap is measured; the good joint is not listed as wrong; no new warning in the model |
| **TZ7** | `EXPORT_MODEL_TO_GBXML` (Publish): a model with spaces | The file opens in an energy tool. **Negative:** the same name again without saying to replace it - refused |
| **TZ8** | `EXPORT_VIEWS_TO_CAD_FORMAT` (Publish): one 3D view to STL and OBJ (2024) and STEP (2025) | The files open. **Negative:** STEP on 2024 is refused by name; one name already there stops all before any file is written |
| **TZ9** | `EXPORT_FABRICATION_TO_PCF` (Publish): five fabrication parts | The number of parts it counts in the file is said and matches. **Negative:** a wall handed in is named as left out |
| **TZ10** | `LINK_FILES` version 4, a Navisworks file on Revit 2026, origin to origin | It shows in Manage Links. **Negative:** on 2024 it is refused and names Insert > Coordination Model |

### Run on Revit 2024, 2026-12-27

Cards from main `dba1e2284`, on a new scratch model that was not saved as proof of anything; not workshared. Run by the session that had Revit open and
reported to the one that wrote this page, which had none. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| TZ4 | **PASS.** One added, one taken out; taking out the last two REFUSED | - |
| TZ5 | **Part, PASS**, the negative | a model that copy-monitors two levels |
| TZ7 | Not run: the model has no energy model, and the reply says so | all of it |
| TZ8 | **Part, PASS** on 2024. STL and OBJ written; STEP refused by name; a name already there refused | the two files opened; STEP on Revit 2025 |

### Run on Revit 2024, 2026-12-27 (evening)

Cards from main `dba1e2284`, on a scratch project, changes kept in it. Run by the session that had Revit open and
written up by one that had none, from its replies. **No run here is a proof: nothing is signed or promoted.** A row
not named here did not run.

| ID | Result | Left |
|---|---|---|
| TZ1 | **Part, PASS.** `set-link-display` v1: By Linked View with no linked view named, with a view the link has not got, and a word it does not know, each REFUSED; By Host View on a view already so read NOTHING CHANGED | By Linked View itself (the link had no plan); the row's own negative, a template that holds the links; the dialog look |
| TZ2 | **Part, PASS.** `edit-panel-schedule` v1: a spare on an empty slot and spaces on 2 to 4, kept; a slot in use and a word it does not know REFUSED, nothing changed. What removing and moving did is being repaired in another session and is not written here | moving a real circuit - the panel had no distribution system; the schedule look |

Nothing here signs or promotes anything.

### Later run on Revit 2024, 2026-12-27 (fifth batch)

Main `831bc8597` unless a row names another head, a scratch project, by hand through Heron. No proof:
nothing is signed or promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| TZ1 | **Part, PASS**, the positive: By Linked View and back By Host View, each naming what it was; *nope* refused | the template negative; the dialog |
