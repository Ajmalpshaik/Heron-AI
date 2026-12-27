# Needs checking — Group TR

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group TR - SET_DEFAULT_VIEW_TEMPLATE version 1 sets the view template a view type gives every new view - PARTLY RUN ON REVIT 2024 (2026-12-27)

**Tracked as GitHub issue [#2106](https://github.com/Ajmalpshaik/Heron-AI/issues/2106) since 2026-12-20** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** made for [Group TQ](group-tq.md) check TQ1 (issue #2100), on Ajmal PS's yes on 2026-12-20: a small
MODIFY tool the main Heron folder has not got, to put in use from a worktree. Nothing in the library SET a view
type's "View Template applied to new views" - `SELECT_VIEW_TEMPLATES`, `FIND_PURGEABLE_ELEMENTS` and
`REPORT_VIEW_FILTERS` only read it. New card
[`set-default-view-template`](../../brain/fragments/set-default-view-template/fragment.yaml), DRAFT: each view
given names its view type ("1 - Mech" names Floor Plan); the template is checked with Revit's own
`IsValidDefaultTemplate` before anything is written, a name that does not fit is refused with the templates that
would, "none" takes the template off, a type already so is not written, and what the type holds is read back.

**What has been checked, and where:** without Revit only - the card check, the fragment compile on Revit 2020 to
2027, the routing check on a scratch store, and the job file read back with `batch-prove.py --dry-run`. **What ran in
Revit since is in the results below.**

**Where:** Ajmal PS's PC, Revit 2024, on a NEW project made from Revit's default Mechanical template - never a
working model. Job file
[`tools/jobs/set-default-view-template-mech-new-project-2026-12-20.yaml`](../../tools/jobs/set-default-view-template-mech-new-project-2026-12-20.yaml);
read its template and elevation names from the project first (`SELECT_VIEW_TEMPLATES`, `FIND_VIEWS`) and change
them in the job if they differ.

| ID | Do this | Pass looks like |
|---|---|---|
| **TR1** | **Positive.** `views` = *1 - Mech*, `templateName` = a floor plan view template the project has that is not already the Floor Plan type's default (or *none* if it has one) - dry run, then for real | `typesSet` 1, `viewTypes` *"Floor Plan: was ..., now ..."*; the dry run changes nothing; kept, the Floor Plan type's Type Properties show it under *View Template applied to new views*, and a new floor plan made BY HAND afterwards carries it (one Heron makes does not: [row 5b-2416](../fragment-issues/row-5b-2416.md)). *1 - Mech* keeps the template it had |
| ~~**TR2**~~ | **Negative.** A SCHEDULE template with `views` = an elevation, then a floor plan. (A floor plan template on an elevation stood here until 2026-12-27: Revit's own `IsValidDefaultTemplate` says yes to that one, so it is no negative.) | `typesSet` 0, `refused` naming the view type, `validTemplates` listing the ones that fit; nothing written |
| ~~**TR3**~~ | **Already so.** TR1 run again after it was kept | `typesSet` 0, the type in `alreadySo`, nothing written |

### Run on Revit 2024, 2026-12-27

Cards from main `dba1e2284`, on a new scratch model that was not saved as proof of anything; not workshared. Run by the session that had Revit open and
reported to the one that wrote this page, which had none. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| TR1 | **Part, PASS** for the type: the dry run changed nothing; kept, *Architectural Plan: was Architectural Plan, now Site Plan*. A plan Heron made afterwards carries no template: [row 5b-2416](../fragment-issues/row-5b-2416.md) | a plan made by hand; *View Template applied to new views* looked at |
| TR2 | **PASS**, corrected. A floor plan template on an elevation type was ACCEPTED, as Revit itself does; it lists 40 of the model's templates as fitting an elevation. The template *Schedule Typical* was REFUSED on the elevation type and on the plan type, nothing written | - |
| TR3 | **PASS.** `typesSet` 0, the type named in `alreadySo` | - |

Nothing here signs or promotes anything.
