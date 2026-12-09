# Needs checking — Group SE

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group SE - COUNT_BY_SPATIAL_CONTAINER names each element's room, and REPORT_FAMILY_FORMS' join line on a family with a real join - NOT RUN IN REVIT (2026-12-03)

**Tracked as GitHub issue [#1703](https://github.com/Ajmalpshaik/Heron-AI/issues/1703) since 2026-12-03** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** [row 158](../fragment-issues/section-5-rows-151-175.md), GitHub issue
[#954](https://github.com/Ajmalpshaik/Heron-AI/issues/954), the owner's choices (a) and (b), answered 2026-12-03
(the "Recommendation for Ajmal (Q11)" comment, accepted as written). Worked in a cloud container with no Revit
(session B15).

- **(a)** *"which room is each device in"* was declared on `ASSIGN_LOCATION_DATA`, which writes the answer onto
  the elements ([D-86](../decisions/D-86.md)). [`count-by-spatial-container`](../../brain/fragments/count-by-spatial-container/fragment.yaml)
  (`COUNT_BY_SPATIAL_CONTAINER`) already found each element's room and only counted it; **version 5** (on top of version 4, row 5b-2057's ceiling-void rule, Group SC) also lists
  each element handed in - category, name, id - with the room, space or zone it was counted in
  (`elementContainers`). Its C# moved, so it is **DRAFT until re-proved**: a READ, so it still answers in chat,
  marked DRAFT. Version 3's proof (2026-11-24, Revit 2024) is kept on the card as the record.
- **(b)** *"which forms are joined in this family"* moved from `COMBINE_FAMILY_FORMS` to
  [`report-family-forms`](../../brain/fragments/report-family-forms/fragment.yaml) (`REPORT_FAMILY_FORMS`, PROVEN
  v7, unchanged), whose `combinationList` already gives every join or cut with its members. **Its proof family
  had 0 joins**, so that line has never been seen on a family with a real one. This look does not block the move.

Version 5 compiles on 2020 to 2027 (`tools/check-fragments-compile.py`, 2026-12-03). Measured main against the
branch with `tools/score-routing.py --sentences tests/data/routing-sentences-2026-12-03-b15.yaml` on lexical.
**Nothing here has run in Revit.**

**Where:** any release, the add-in from `main` once this merges (`python tools/heron-ready.py`). A **scratch copy**
of any project or family - never a working model. Both cards are READ and open no transaction. Job file for SE1-SE2:
[`tools/jobs/spatial-container-each-element-2026-12-03.yaml`](../../tools/jobs/spatial-container-each-element-2026-12-03.yaml).

| ID | Do this | Pass looks like |
|---|---|---|
| **SE1** | On Level 1 place two Generic Models in one placed room, one in a second room, one outside every room. Select the four: `COUNT_BY_SPATIAL_CONTAINER`, `containerKind` room | `elementContainers` four lines, each *"Generic Models - <name> (id N): <room name> <number>"*; the two in the first room under its name, the one outside under *"(in no room)"*; `groupCounts` 2, 1, 1 as version 3 gave; `placed` 3, `unplaced` 1 |
| **SE2** | *Negative.* The same four, `containerKind` *ZZZNOTHINGHERE*. Then Edit > Undo's list | *"is not a container this fragment knows"*; `elementContainers` empty, `groupNames` empty; nothing from either run in the undo list. **FAIL:** any line listed |
| **SE3** | In a scratch family (File > New > Family, Generic Model) make two extrusions that overlap and Join them (Modify > Join Geometry) - one join. `REPORT_FAMILY_FORMS`, `which` all | `combinationList` one line: the join's unique id, then both extrusions' unique ids, the same ones `formList` gives those forms; findings *"1 join(s) or cut(s)"* |
| **SE4** | *Negative.* Unjoin them (Modify > Unjoin Geometry), or open a family with no join. The same | `combinationList` empty and findings *"0 join(s) or cut(s)"* - the line must not repeat the last family's joins |

**Seen since, NOT struck - audit A37, 2026-12-09 (a cloud container; nothing run here).** Evidence on `main` that
touches these rows, and why none is struck:

- **SE1-SE2:** [`count-by-spatial-container`](../../brain/fragments/count-by-spatial-container/fragment.yaml) version 5
  is PROVEN by the owner's proof of 2026-12-05 (Revit 2024, *Snowdon Towers Sample HVAC*): `containerKind` space,
  10 elements all placed, `elementContainers` 10 lines; negative `ZZZNOTHINGHERE` - *"is not a container this fragment
  knows"*, `elementContainers` 0, `groupNames` 0. Not SE1: rooms were not the kind, and no element outside every
  container was handed in, so *"(in no room)"* and `unplaced` 1 were never seen. Not SE2: the undo list was not
  recorded.
- **SE3-SE4:** [`report-family-forms`](../../brain/fragments/report-family-forms/fragment.yaml) version 8, PROVEN
  2026-12-04 (Revit 2020, *qs-free*), and [Group RZ](group-rz.md)'s RZ5 run read a family with one **void cut**:
  `combinationList` one line, the cut's unique id then both members' ids, the same ids `formList` gives them;
  findings *"1 join(s) or cut(s)"*. The same family read before the cut gave `combinationList` empty and
  *"0 join(s) or cut(s)"*. Not SE3: a cut, not two solids joined with Join Geometry. Not SE4: the no-join read came
  first, so whether a later read repeats the last family's joins was not seen.
