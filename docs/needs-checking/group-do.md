# Needs checking — Group DO

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-10-12 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group DO - model and file setup: files linked, link paths switched, links' shared coordinates checked, material textures read, unused images found (2026-10-12)

**Tracked as GitHub issue [#905](https://github.com/Ajmalpshaik/Heron-AI/issues/905) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Reconciled against main 2026-12-03 (R3, a cloud session, no Revit; nothing was run).** Of the five cards this group named, `unload-links`, `set-link-path-type`, `report-material-textures` and `find-unused-images` were retired on 2026-11-01 (commit d0d7ca68, #777); `check-link-coordinates` is DRAFT at version 2 and `link-files` at version 3 (`reload-links` DRAFT at version 3). DO7 is listed by the issue as settled but is not: two cards were retired without ever being signed, and two are DRAFT again.

The fifth batch of the gap fill (`work-notes/plans/gap-fill-2026-10-12.md` *(retired 2026-12-04, row 5b-2146 - its rules in the `heron-fragment-author` agent, its limits in [52](../52-revit-ribbon-coverage.md#the-api-cannot-do-it-or-needs-another-api))*).

**What was built - five new capabilities.** `LINK_FILES` (FRG-DOC-043): a Revit model or CAD drawings, one,
several or a folder - `RELOAD_LINKS` and `UNLOAD_LINKS` act on links already there. `SET_LINK_PATH_TYPE` (044).
`REPORT_MATERIAL_TEXTURES` (045), read without naming the appearance-asset types. `CHECK_LINK_COORDINATES`
(FRG-QA-035). `FIND_UNUSED_IMAGES` (FRG-SEL-036), which deletes nothing: it hands the images to
`DELETE_ELEMENTS`, the one delete path, already PROVEN.

**Not built, and recorded in the plan:** save-as and compact (Revit cannot save a document while a change is
open, and every fragment runs inside one); repathing or removing a texture (needs the appearance-asset
namespace added to the fragment contract - a decision for the owner); removing non-primary design options
(`SELECT_BY_DESIGN_OPTION` then `DELETE_ELEMENTS` already does it).

**What the code assumes and only Revit can say:** that `ProjectLocation.GetProjectPosition` of a point is that
point's shared coordinates in both the host and the link; that a bitmap property's text is reachable by
reflection on every release; that `RevitLinkType.PathType` can be set inside a transaction.

**Measured without Revit, 2026-10-12.** Every Revit API member was read off `RevitAPI.xml` in the Nice3point
reference packages for all eight releases. Each fragment compiles on every release it declares
(`tools/check-fragments-compile.py`, all eight run), passes the author gate, and the job file reads `5 WOULD RUN`
under `batch-prove --dry-run`. **Nothing below has run in Revit.**

Never on a working project. With `HERON_CLIENT_ID=heron-pc`, `--session <process id>` when two Revits are
connected, and `< /dev/null` on every line.

| # | Run | Look for |
|---|---|---|
| **DO1** | Arrange on **Revit 2024**: the two scratch projects the header of [`gap-fill-model-setup-2026-10-12.yaml`](../../tools/jobs/gap-fill-model-setup-2026-10-12.yaml) describes | the link-test folder, the moved link, the missing texture, the three images |
| **DO2** | `python tools/batch-prove.py tools/jobs/gap-fill-model-setup-2026-10-12.yaml`, both titles filled | linked 3 then 0; path types switched then none found; the missing texture named then none; the moved link named then no links; one unused image then none. Look at Manage Links afterwards - nothing new: rollback has failed on this PC before (BD1) **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION n/a.** `unload-links`, `set-link-path-type`, `report-material-textures` and `find-unused-images` (all retired) moved on since this check was written. Four of the job's five cards no longer run; ask the same of the live cards. |
| **DO3** | check-link-coordinates by hand on a link placed by shared coordinates and not moved | `agreeing` 1, nothing mismatched **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 2 (DRAFT).** `check-link-coordinates` moved on since this check was written. Run this item on version 2. |
| **DO4** | find-unused-images, then `DELETE_ELEMENTS` with expect_from the find, kept | only the unused image gone from Manage Images; the placed one and the Type Image one still there **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION n/a.** `find-unused-images` (retired) moved on since this check was written. `delete-elements` is PROVEN at version 5 (2026-11-26); the find half has no card to run. |
| **DO5** | link-files with placement shared on a folder of drawings set out to the survey | each lands on its coordinates **Proof read 2026-12-03 (R3, a cloud session, no Revit) - RE-RUN ON VERSION 3 (DRAFT).** `link-files` moved on since this check was written. Run this item on version 3. |
| **DO6** | The rest on **Revit 2020** and **2027** | the same answers. Compiled on all eight releases; what Revit DOES was measured on none |
| **DO7** | The signatures, on the owner's word only, after the rows above | `python brain/heron_validate.py accept <fragment> --by "Ajmal PS"` for each of the five **Proof read 2026-12-03 (R3, a cloud session, no Revit) - STILL OWED.** Not struck although the issue lists it as settled: `report-material-textures` and `find-unused-images` were retired with no proof at all, `set-link-path-type` was signed 2026-10-18 and retired, and `check-link-coordinates` (v2) and `link-files` (v3) are DRAFT. No signature is owed on a retired card; the two DRAFT cards need one after their run. |

### Ready to run (2026-12-09)

*Written 2026-12-09 (J10, a cloud session, no Revit; nothing was run).* Of this group's five cards three are retired:
`set-link-path-type`, `report-material-textures`, and `find-unused-images` (its job moved to `find-purgeable-elements`,
PROVEN at version 3). `check-link-coordinates` is PROVEN at version 2 on Revit 2024 (2026-12-05); `link-files` is DRAFT
at version 3. The old job file [`gap-fill-model-setup-2026-10-12.yaml`](../../tools/jobs/gap-fill-model-setup-2026-10-12.yaml)
names retired cards - do not run it.

- **DO1** - by hand, Revit 2024: make the two scratch projects that file's header describes (`Heron Gap Fill Setup
  Test` with the `link-test` folder, the link moved 500 mm, the three images; `Heron Empty Test`). Save both under
  `%TEMP%\heron-work`.
- **DO2** - the live write card, as a job file (rolled back, Ask to Keep off), in `links-mk` (Group MK's model):
  `python tools/batch-prove.py tools/jobs/stale-reprove-2026-12-03.yaml --only link-files --session <2024 pid>` -
  dry run 2026-12-09: *1 job(s): 1 WOULD RUN*. Pass: PASS, negative `linked 0` naming `structure.ifc`, positive one
  point cloud. Then look at Manage Links - nothing new (BD1).
- **DO3** - in `Heron Gap Fill Setup Test` BEFORE the link is moved (or Ctrl+Z the move): type *"Check the linked
  models' shared coordinates, 0 mm tolerance."* Pass: that link agrees, nothing mismatched. Then move it 500 mm and ask
  again: it is named as disagreeing.
- **DO4** - in `Heron Gap Fill Setup Test`: *"Find the unused images."* Pass: only the image used nowhere is named, not
  the one on the sheet and not the Type Image. Then *"Delete them."* - Revit asks Keep or Discard: look at Manage Images
  first (only the unused one gone), then **Discard**.
- **DO5** - put two `.dwg` files set out to the survey in a folder (OWNER: which drawings), then in a scratch copy whose
  shared coordinates match them: *"Link every drawing in <folder> by shared coordinates."* Before pressing Keep or
  Discard, look in plan: each drawing must land on its survey position. Then **Discard**. Fail: a drawing at the origin.
- **DO6** - Revit 2020: `check-link-coordinates` on another release, as a job file. First reload the link in `Night Rig
  1126` (Manage Links > Reload - the 2026-11-26 night left it NOT LOADED), then
  `python tools/batch-prove.py tools/jobs/night-1126-r6-links-revit2020-2026-11-26.yaml --only check-link-coordinates --release 2020 --session <2020 pid>`
  - dry run 2026-12-09: *1 job(s): 1 WOULD RUN*. Then `python brain/heron_validate.py review check-link-coordinates@2020`.
  `link-files` on Revit 2020 is blocked: a Revit link reads `linked 0` there (row 5b-2066, OPEN). Revit 2027 is not on
  the PC.
- **DO7** - the owner's signatures only, after DO2 and DO6 pass: `python brain/heron_validate.py accept link-files --by
  "Ajmal PS"` and `python brain/heron_validate.py accept check-link-coordinates --release 2020 --by "Ajmal PS"`. Nothing
  is owed on a retired card.
