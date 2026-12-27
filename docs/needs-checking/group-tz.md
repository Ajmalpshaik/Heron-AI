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

Nothing here signs or promotes anything.
