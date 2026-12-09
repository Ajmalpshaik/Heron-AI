# Needs checking — Group DN

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-10-12 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group DN - views and sheets: 3D cameras, cut planes read and moved, browser organisation, templates compared, link display, room elevations refitted, viewport types and title lines, assemblies (2026-10-12)

**Tracked as GitHub issue [#987](https://github.com/Ajmalpshaik/Heron-AI/issues/987) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

The fourth batch of the gap fill (`work-notes/plans/gap-fill-2026-10-12.md` *(retired 2026-12-04, row 5b-2146 - its rules in the `heron-fragment-author` agent, its limits in [52](../52-revit-ribbon-coverage.md#the-api-cannot-do-it-or-needs-another-api))*).

**What was built - ten new capabilities.** `SET_VIEW_CAMERA` (FRG-VIEW-128) - `CREATE_3D_VIEW` is PROVEN and
makes an isometric default, so it was not widened. `REPORT_VIEW_CUT_PLANES` and `MOVE_VIEW_CUT_PLANE`
(FRG-VIEW-129, 130). `REPORT_BROWSER_ORGANIZATION` (131), `COMPARE_VIEW_TEMPLATES` (132) - `REPORT_VIEW_TEMPLATE_CONTROL`
reads one view. `REPORT_LINKED_VIEW_USAGE` (133, Revit 2024 on). `REFIT_ROOM_ELEVATIONS` (134).
`REPORT_VIEWPORT_TYPES` and `SET_VIEWPORT_TITLE_LINE` (FRG-SHT-030, 031; the title line 2022 on).
`CREATE_ASSEMBLY` (FRG-ELE-080) - `CREATE_ASSEMBLY_VIEWS` needs an assembly that exists.

**What the code assumes and only Revit can say:** that a section's viewer is the Viewers element of the same
name, so moving it moves the cut plane; that a crop box set on an interior elevation holds; that a viewport's
title outline is a fair width to fit its line to; that `LinkVisibility` reads as the Revit Links tab shows.

**Measured without Revit, 2026-10-12.** Every Revit API member was read off `RevitAPI.xml` in the Nice3point
reference packages for all eight releases. Each fragment compiles on every release it declares
(`tools/check-fragments-compile.py`, all eight run), passes the author gate, and the job file reads `10 WOULD RUN`
under `batch-prove --dry-run`. **Nothing below has run in Revit.**

Never on a working project. With `HERON_CLIENT_ID=heron-pc`, `--session <process id>` when two Revits are
connected, and `< /dev/null` on every line.

| # | Run | Look for |
|---|---|---|
| **DN1** | Arrange on **Revit 2024**: the two scratch projects the header of [`gap-fill-views-2026-10-12.yaml`](../../tools/jobs/gap-fill-views-2026-10-12.yaml) describes (that file also names two DEPRECATED cards; its header says which file runs) | the section, room 101 with its four elevations and one wall moved out, the two templates, two sheets, the link set By Linked View in one plan, the pipe run **Proof read 2026-12-03 (D4, a cloud session, no Revit) - still owed.** Setup, nothing to match. Six of the ten cards this job runs have since been proved on other models by other runs (see DN2). Two are DEPRECATED (set-view-camera and report-view-cut-planes), so the job file's legs for them cannot run as written. The arrangement is still wanted only for the two cards not proved: report-browser-organization (version 2) and report-linked-view-usage (version 2). |
| **DN2** | `python tools/batch-prove.py tools/jobs/gap-fill-views-2026-10-12.yaml --release 2024`, both titles filled (two of its jobs name DEPRECATED cards and are REFUSED - expected; the others run) | each positive answers and each negative is refused or empty as the job's notes say. Look at the model afterwards - nothing left: rollback has failed on this PC before (BD1) **Proof read 2026-12-03 (D4, a cloud session, no Revit) - still owed.** Narrowed. PROVEN and signed by Ajmal PS, each on its own positive and negative and none from this job: move-view-cut-plane v1 (2026-10-18, Project2, Revit 2020), compare-view-templates v1 (2026-10-18, Project1, Revit 2020), report-viewport-types v1 (2026-10-18, Project2, Revit 2020), set-viewport-title-line v1 (2026-10-23, N23 Snowdon HVAC 2024, Revit 2024), create-assembly v2 (2026-11-13, P1102 MEP, Revit 2020), refit-room-elevations v2 (2026-11-20, Rig 1040, Revit 2024). report-browser-organization is PROVEN at version 2 (2026-12-03, Snowdon Towers Sample Architectural, Revit 2024). Not proved: report-linked-view-usage, version 2, DRAFT, no proof (Group PK, PK1). The look at the model afterwards was recorded for none of them. |
| ~~**DN3**~~ | set-view-camera by hand, createIfMissing, kept | a perspective view named as asked, eye at 1600 mm, horizon level; Show Camera in a plan shows it **OBSOLETE 2026-12-03 (D4, a cloud session, no Revit) - `set-view-camera` was merged into `frame-elements-in-camera` on 2026-11-01 and is DEPRECATED, so its call no longer exists.** Its version 2 case (eye and target in mm, a level, a far clip) passed in Group IB as IB2, and `frame-elements-in-camera` made a perspective view in IB1; it is PROVEN at version 8 (signed 2026-11-26, Night Rig 1126, Revit 2020), but that proof framed 10 ducts with `createIfMissing false`, so this item's own case - a view made at eye 1600 mm, horizon level, Show Camera in a plan - is not matched. If it is still wanted it runs on `frame-elements-in-camera`. |
| **DN4** | move-view-cut-plane on Section 1, offsetMm 500, kept | the section line in plan 500 mm further on; `movedMm` 500 **Proof read 2026-12-03 (D4, a cloud session, no Revit) - still owed.** Its positive is answered, the rest is not. `move-view-cut-plane` v1 is PROVEN (2026-10-18, Project2, Revit 2020, rolled back): Section 1, `offsetMm 500`, `movedMm 500`, `newOrigin -100,600,-500`; negative the North elevation, moved 0. Not covered: the run kept, and the section line looked at in plan - the signed proof's `second_route` is NOT ESTABLISHED. |
| **DN5** | refit-room-elevations on room 101, kept | each elevation's crop on the room as it now is, the one facing the moved wall 1000 mm deeper **Proof read 2026-12-03 (D4, a cloud session, no Revit) - RE-RUN ON VERSION 2.** The card moved on to version 2 (2026-11-17: the marker's room is found through a floor plan) and is PROVEN there (2026-11-20, Ajmal PS, Rig 1040, Revit 2024, rolled back): 4 interior elevations of room 1 refitted and read back, crops 3400 x 3038 and 4400 x 3038 mm; negative `roomNumbers=999`, `refitted 0`. Not recorded: a wall moved out 1000 mm, the elevation facing it read 1000 mm deeper, and a kept run. Run this item on version 2. |
| **DN6** | set-viewport-title-line on **Revit 2022** and 2027, lengthMm 80 | each title line 80 mm on the sheet; on 2020 the card is not offered at all **Proof read 2026-12-03 (D4, a cloud session, no Revit) - still owed.** `set-viewport-title-line` v1 is PROVEN (2026-10-23, N23 Snowdon HVAC 2024, Revit 2024, rolled back): 3 title lines set and read back at 77 mm on 2 sheets; negative sheet Z-999, `changed 0`. That is Revit 2024 and 77 mm. This item asks Revit 2022 and 2027, 80 mm and the look on the sheet - none of them run. |
| **DN7** | create-assembly kept, then the same again | Spool 01 in the Project Browser's Assemblies; the second run refused, every pipe already in one **Proof read 2026-12-03 (D4, a cloud session, no Revit) - RE-RUN ON VERSION 2.** `create-assembly` was rebuilt at version 2 (2026-11-12: made in one transaction, named in the next) and is PROVEN there (2026-11-13, Ajmal PS, P1102 MEP, Revit 2020, rolled back): an assembly of 10 ducts made, named and read back; negative a naming category no category has, nothing made. Not recorded: pipes (Spool 01), a kept run seen in the Project Browser, the second run - `alreadyInOne` was 0 in the proof. Run this item on version 2. |
| **DN8** | The rest on **Revit 2020** and **2027** | the same answers. Compiled on every declared release; what Revit DOES was measured on none **Proof read 2026-12-03 (D4, a cloud session, no Revit) - still owed.** The releases the recorded proofs ran on: Revit 2020 (move-view-cut-plane, compare-view-templates, report-viewport-types, create-assembly) and Revit 2024 (refit-room-elevations, set-viewport-title-line, report-browser-organization at version 1). Revit 2027: none. |
| **DN9** | The signatures, on the owner's word only, after the rows above | `python brain/heron_validate.py accept <fragment> --by "Ajmal PS"` for each of the ten **Proof read 2026-12-03 (D4, a cloud session, no Revit) - still owed.** Narrowed. Signed PROVEN by Ajmal PS: the six named at DN2. set-view-camera and report-view-cut-planes are DEPRECATED, so there is nothing to sign. Still to sign, on the owner's word only: report-linked-view-usage (DRAFT, no proof); report-browser-organization is PROVEN at version 2. |

**Deep reconciliation 2026-12-03 (D4, a cloud session, no Revit; issue #987; nothing was run and nothing signed).** Each owed item was read against the card's current version and the proof block on it as `main` holds it (model, release, positive and negative), and against DEPRECATED merges. An item is struck only where a recorded run on a named model covers its own case, negative included. Struck as OBSOLETE: DN3 (`set-view-camera` is DEPRECATED, merged into `frame-elements-in-camera`; the text is kept). Re-run on a new version: DN5 and DN7 (version 2). Still owed: DN1, DN2, DN4, DN6, DN8, DN9. Six of the ten cards this group names are PROVEN by runs of their own; two are DEPRECATED; `report-browser-organization` (version 2) and `report-linked-view-usage` (version 2, Group PK) are the two not proved.

### Ready to run (2026-12-09)

Written 2026-12-09 in a cloud session with no Revit - **NOT RUN, nothing passed.** What the cards read on
`main` today: move-view-cut-plane v1, compare-view-templates v1, report-viewport-types v1 and create-assembly
v2 PROVEN on Revit 2020; refit-room-elevations v2, set-viewport-title-line v1 and **report-browser-organization
v2 PROVEN on Revit 2024** - the last signed 2026-12-03 (Snowdon Towers Sample Architectural, by tracking), after
the reconciliation above called it DRAFT; **report-linked-view-usage v2 is the one card still DRAFT.** No card
here has a `proof.releases` entry. `HERON_CLIENT_ID=heron-pc` and `--session <pid>` on every line; never a
working project. Revit 2027 lines run only if Revit 2027 is on the PC (draft-night-e's header of 2026-12-03 says
2020 and 2024 only) - look first.

- **DN1 - arrange, by hand.** (a) "Heron Gap Fill Views Test", built in **Revit 2020** from the metric
  Architectural template, exactly as [the new job file's header](../../tools/jobs/j9-dn-views-new-releases-2026-12-09.yaml)
  says (Section 1; room 101 with four interior elevations, then one wall moved out 1000 mm; templates Heron A
  and Heron B at 1:50; sheets A101 and A102 with a "Title w Line" viewport each; three pipes and two fittings on
  Level 1), saved; for 2027, Save As in Revit 2027 under the same title. (b) For report-linked-view-usage, the
  PK file's model: "Snowdon-scratch_ajmal.al" (Revit 2024, six links) with one plan's Revit Links tab set By
  Linked View by hand, and "Project1" with no link. PASS: both saved and open. Nothing to judge.
- **DN2 - a job, reused (Revit 2024).** `python tools/batch-prove.py tools/jobs/pk-snowdon-scratch-revit2024-2026-11-21.yaml --only report-linked-view-usage --session <pid>`
  ([the file](../../tools/jobs/pk-snowdon-scratch-revit2024-2026-11-21.yaml), Group PK's PK1 job; dry run on
  2026-12-09: `1 job(s): 1 WOULD RUN`). PASS: `PASS`; negative `linkCount` 0 and the one finding *No link's
  name starts "No Such Link".*; positive lists the plan set By Linked View. FAIL: `POSITIVE EMPTY` (no plan set
  By Linked View - the arrangement) or `NEG NOT EMPTY`. Then look at the model: nothing changed. The other cards
  DN2 named are DN8's.
- **DN4 - in the chat, kept (Revit 2020, "Heron Gap Fill Views Test", Ask to Keep ON).** Type: *"move the cut
  plane of Section 1 500 mm further on"*. Press **Keep**. Open the Level 1 plan. PASS: the answer says `movedMm`
  500, and the section line in plan sits 500 mm further on in the direction it looks. FAIL: the line did not
  move, moved another distance, or the other way. Then **Ctrl+Z** once - it goes back.
- **DN5 - in the chat, kept (the same model; the wall already moved out 1000 mm).** Type: *"refit the interior
  elevations of room 101"*. Press **Keep**. Open the four elevations. PASS: each crop sits on the room as it is
  now, and the one facing the moved wall reaches about 1000 mm deeper than its opposite. FAIL: a crop still on
  the old wall, or cutting the room. Then **Ctrl+Z**. (The rolled-back reading is also in the DN8 job.)
- **DN6 - a job on Revit 2027, a look, and a refusal on 2020.** Revit 2027: in the DN8 2027 command below,
  `set-viewport-title-line` sets 80 mm on A101 and A102 (rolled back). Then in the chat, Ask to Keep ON: *"set
  the viewport title lines on sheets A101 and A102 to 80 mm"*, **Keep**, open both sheets. PASS: each title
  line 80 mm long on the sheet. FAIL: another length. **Ctrl+Z.** Revit 2020: type the same sentence. PASS:
  Heron says it cannot be done on Revit 2020 (the card is 2022 on). FAIL: it tries. **Revit 2022: cannot be made
  ready** - no Revit 2022 is recorded on the PC.
- **DN7 - in the chat, kept, then again (Revit 2020, the same model).** Type: *"make an assembly called Spool 01
  from the pipes on Level 1"*. Press **Keep**. Look in the Project Browser under Assemblies. PASS: Spool 01 is
  there with the pipes in it. Type the same sentence again. PASS: refused, every pipe already in an assembly
  (`alreadyInOne`), nothing made. FAIL: a second assembly. Then **Ctrl+Z** back to before the first.
- **DN8 - jobs on new releases, and one tracking line.** Revit 2027:
  `python tools/batch-prove.py tools/jobs/j9-dn-views-new-releases-2026-12-09.yaml --release 2027 --session <pid>`
  (six cards; dry run on 2026-12-09: `6 job(s): 6 WOULD RUN`). Revit 2020, the one card proved on 2024 that
  2020 can run:
  `python tools/batch-prove.py tools/jobs/j9-dn-views-new-releases-2026-12-09.yaml --release 2020 --only refit-room-elevations --session <pid>`
  (`1 job(s): 1 WOULD RUN`). PASS: `PASS` on each, the answers as each job's `note:` says. FAIL: any other
  verdict - write it here. report-browser-organization cannot come back empty, so it is tracked by hand, on
  2020 and again on 2027 (the v2 proof's own arrangement):
  `python mcp/client/heron_bridge_client.py validate --session <pid> --in "Heron Gap Fill Views Test" --out brain/proof-drafts/runs/report-browser-organization@2020.json --write --setup create-sheets --set titleBlockName=none --vary "numbers=HZ-T1|HZ-T1,HZ-T2|HZ-T1,HZ-T2,HZ-T3" --vary-field organization report-browser-organization`
  (`@2027` on 2027), then `python brain/heron_validate.py draft report-browser-organization --release 2020 --from brain/proof-drafts/runs/report-browser-organization@2020.json`.
  PASS: the Sheets line reads 1, then 2, then 3 more shown. FAIL: the same count three times.
- **DN9 - the owner's signatures only.** After DN2's PASS, read the draft and, if it holds:
  `python brain/heron_validate.py accept report-linked-view-usage --by "Ajmal PS"`. After each DN8 PASS:
  `python brain/heron_validate.py review <card>@<release>`, then `python brain/heron_validate.py accept <card> --release <release> --by "Ajmal PS"`.
  Nobody else types these.
